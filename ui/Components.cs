// SPDX-License-Identifier: GPL-3.0-or-later
// Coastline desktop support files. Only the embedded, named entries are staged.
// No installer or program from an archive is run.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Collections.Generic;

internal static class Components {
    static readonly string[][] Files=ReadManifest();
    static string[][] ReadManifest(){
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("components.txt"))){
            var files=reader.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Split('|')).ToArray();
            foreach(var row in files){
                if(row.Length!=6 || !row[1].StartsWith("https://") || row[5].Length!=64 ||
                   (row[2].Length!=0 && row[2].Length!=64) || Path.IsPathRooted(row[4]) ||
                   row[4].Contains("..") || row[4].Contains(":") ||
                   (row[0]=="Shaders" && !row[4].StartsWith("shader-replace/")))
                    throw new InvalidDataException("Invalid support file list");
            }
            if(files.Select(r=>r[4]).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=files.Length)
                throw new InvalidDataException("Duplicate component entry");
            return files;
        }
    }
    static IEnumerable<string[]> Needed(string dir,Setup profile){
        var v=profile.V;
        var parts=new HashSet<string>{"D3D12","SDL3","DLSS","Streamline","Shaders"};
        if(v["upscaler"]=="fsr"||v["frame_generator"]=="fsr")parts.Add("FSR");
        if(v["upscaler"]=="xess"||v["frame_generator"]=="xess")parts.Add("XeSS");
        if(v["int8"]!="off")parts.Add("DLSSINT8");
        if(v["ray_reconstruction"]=="on")parts.Add("DLSSRR");
        if(v["frame_warp"]=="on")parts.Add("DLSSLATEWARP");
        if((v["frame_generator"]=="dlss" || v["frame_generator"]=="default") &&
            (v["mfg"]=="on" || (v["mfg"]=="Auto" && new[]{"3x","4x"}.Contains(v["frame_generation"]))))parts.Add("MFG");
        return Files.Where(row=>parts.Contains(row[0]) && !File.Exists(Path.Combine(dir,row[4])));
    }
    internal static string Missing(string dir,Setup profile){
        return String.Join(", ",Needed(dir,profile).Select(r=>r[0]).Distinct());
    }
    internal static void Verify(string path,string expected){
        using(var sha=SHA256.Create())using(var stream=File.OpenRead(path)){
            if(!String.Equals(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-",""),expected,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("SHA-256 verification failed for "+Path.GetFileName(path));
        }
    }
    internal static void Install(string dir,Setup profile,Action<string> status) {
        var groups=Needed(dir,profile).GroupBy(r=>r[1]).ToArray();
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var buffer=new byte[131072];
        for(int n=0;n<groups.Length;n++){
            var group=groups[n];
            var item=group.First();
            var title=(n+1)+" / "+groups.Length+"   "+item[0];
            status("Connecting   "+title);
            var temp=Path.Combine(Path.GetTempPath(),"Coastline-"+Guid.NewGuid().ToString("N")+".part");
            try {
                var request=(HttpWebRequest)WebRequest.Create(group.Key);
                request.UserAgent="Coastline/1.2";
                request.Timeout=60000;
                request.ReadWriteTimeout=60000;
                using(var reply=(HttpWebResponse)request.GetResponse()){
                    if(reply.ResponseUri.Scheme!=Uri.UriSchemeHttps)throw new InvalidDataException("Expected a secure download");
                    using(var input=reply.GetResponseStream())
                    using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        int count;
                        long total=0,next=0;
                        while((count=input.Read(buffer,0,buffer.Length))>0){
                            total+=count;
                            if(total>1024L*1024*1024)throw new InvalidDataException("Unexpected component size");
                            output.Write(buffer,0,count);
                            if(total>=next){
                                status(title+"    "+(reply.ContentLength>0 ? (100*total/reply.ContentLength)+"%" : (total>>20)+" MiB"));
                                next=total+1048576;
                            }
                        }
                    }
                }
                status("Verifying   "+title);
                bool archive=item[2].Length>0;
                Verify(temp,archive?item[2]:item[5]);
                using(var zip=archive?ZipFile.OpenRead(temp):null){
                    foreach(var row in group){
                        var dest=Path.Combine(dir,row[4]);
                        if(File.Exists(dest))continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(dest));
                        var stage=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
                        try{
                            if(zip==null)File.Copy(temp,stage);
                            else {
                                var member=zip.GetEntry(row[3]);
                                if(member==null)throw new InvalidDataException("Missing component "+row[3]);
                                member.ExtractToFile(stage);
                            }
                            Verify(stage,row[5]);
                            File.Move(stage,dest);
                        }finally{if(File.Exists(stage))File.Delete(stage);}
                    }
                }
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        if(Missing(dir,profile).Length!=0)throw new IOException("Some support files are missing.");
    }
}
