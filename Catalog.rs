#[allow(dead_code)]
#[path="runtime/crates/larp-game/src/settings.rs"]
mod schema;
fn main() {
    for s in schema::SETTINGS {
        let opts=s.choices.iter().map(|v|v.text).collect::<Vec<_>>().join("|");
        let timing=match s.when {
            schema::When::Now=>"Live",
            schema::When::Reset=>"Frame reset",
            schema::When::Start(_)=>"Restart",
        };
        println!("{}\t{:?}\t{}\t{}\t{}\t{}\t{}",s.key,s.page,s.label,s.about,opts,s.env.unwrap_or(""),timing);
    }
}
