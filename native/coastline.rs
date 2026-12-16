//! Coastline 1.0, 2026-12-16. New admission controller for small VRAM budgets.
//! No in-flight resources are touched. Rejections use the existing system
//! memory path and are still candidates for promotion after a real read.
const MIB: u64 = 1 << 20;
const MAX_BUDGET: u64 = 6656 * MIB;
const RECOVERY_FRAMES: u32 = 120;

#[derive(Debug)]
pub(super) struct Governor {
    live: u64,
    limit: u64,
    held: u64,
    stable: u32,
    last_frame: u64,
}

impl Governor {
    pub(super) const NEW: Self = Self {
        live: 0, limit: u64::MAX, held: 0, stable: 0, last_frame: u64::MAX,
    };

    // DXGI's current allowance includes the driver, the render targets and
    // the rest of our pools. Estimate their combined cost by subtraction.
    // Restrict new *optional* copies during warmup, well before the first
    // pressure sample. Respond at once to a spike, then reopen gradually.
    pub(super) fn sample(&mut self, frame: u64, budget: u64, used: u64, copies: u64) {
        if budget == 0 || budget > MAX_BUDGET {
            *self = Self::NEW;
            return;
        }
        self.live = copies;
        let other = used.saturating_sub(copies);
        let margin = (budget / 14).clamp(256 * MIB, 448 * MIB);
        let desired = budget.saturating_sub(other).saturating_sub(margin)
            .min((budget / 8).clamp(320 * MIB, 768 * MIB));
        if desired <= self.limit {
            self.limit = desired;
            self.stable = 0;
        } else if frame != self.last_frame {
            self.stable += 1;
            if self.stable >= RECOVERY_FRAMES {
                self.limit = desired.min(self.limit + 32 * MIB);
                self.stable = 0;
            }
        }
        self.last_frame = frame;
        // Read-active shadows can use the final quarter of the allowance.
        self.held = self.limit / 4;
    }

    pub(super) fn remaining(&self, admitted: u64, hot: bool) -> u64 {
        self.limit.saturating_sub(if hot { 0 } else { self.held })
            .saturating_sub(self.live).saturating_sub(admitted)
    }

    pub(super) fn stats(&self) -> (u64, u64) {
        (self.live / MIB, self.limit / MIB)
    }
}

// While within a small overshoot, coarsen far and middle bands before
// the nearest band. Keep the upstream emergency path during a large
// overshoot or actual streaming failure. Resume only after a stable run.
pub(super) fn near_guard(remaining: u32, budget: u64, used: u64, failed: bool, pool_milli: u64) -> u32 {
    if budget == 0 || budget > MAX_BUDGET || failed || pool_milli >= 940 ||
        used.saturating_sub(budget) > 192 * MIB {
        RECOVERY_FRAMES
    } else {
        remaining.saturating_sub(1)
    }
}

pub(super) fn detail(normal: u32, near_guard: bool, band: u32) -> u32 {
    if near_guard && band == 3 { normal.min(1) } else { normal }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn boot_preserves_a_hot_lane_and_counts_between_looks() {
        let mut c = Governor::NEW;
        c.sample(0, 5015*MIB, 2400*MIB, 410*MIB);
        assert!(c.remaining(0,false) < 65*MIB);
        assert!(c.remaining(0,true) > 200*MIB);
        assert_eq!(c.remaining(65*MIB,false),0);
        assert_eq!(c.remaining(65*MIB,true),c.remaining(0,true)-65*MIB);
    }
    #[test]
    fn laptop_trace_stops_speculation_and_recovers_slowly() {
        let mut c = Governor::NEW;
        for (frame, used, copies) in [(1,6518,1010),(2,6788,1082),(3,6364,1106),(4,6441,1138)] {
            c.sample(frame,5015*MIB,used*MIB,copies*MIB);
            assert_eq!(c.remaining(0,true),0);
        }
        for _ in 0..400 { c.sample(5,5015*MIB,2200*MIB,0); }
        assert_eq!(c.remaining(0,true),0);
        for f in 6..125 { c.sample(f,5015*MIB,2200*MIB,0); }
        assert_eq!(c.remaining(0,true),32*MIB);
        c.sample(125,5015*MIB,4980*MIB,0);
        assert_eq!(c.remaining(0,true),0);
    }
    #[test]
    fn no_added_limit_on_large_or_unknown_budgets() {
        for b in [0,8192,16384] {
            let mut c = Governor::NEW;
            c.sample(1,b*MIB,512*MIB,128*MIB);
            assert_eq!(c.remaining(0,false),u64::MAX);
        }
    }
    #[test]
    fn near_protection_is_selective_and_emergency_is_immediate() {
        assert_eq!(detail(2,true,3),1);
        assert_eq!(detail(2,true,2),2);
        assert_eq!(detail(2,false,3),2);
        assert_eq!(detail(0,true,3),0);
        assert_eq!(near_guard(0,5015*MIB,5100*MIB,false,650),0);
        assert_eq!(near_guard(0,5015*MIB,6364*MIB,false,650),120);
        assert_eq!(near_guard(0,5015*MIB,4100*MIB,true,650),120);
        assert_eq!(near_guard(0,5015*MIB,4100*MIB,false,940),120);
        assert_eq!(near_guard(120,5015*MIB,4100*MIB,false,850),119);
    }
}
