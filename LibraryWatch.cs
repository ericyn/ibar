// Cover Flow library index. Reads local tags/artwork only, never writes to the Music folder.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
class LibraryWatch {
 static string home=AppDomain.CurrentDomain.BaseDirectory;
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Music")+Path.DirectorySeparatorChar;
 static readonly StringComparer cmp=StringComparer.OrdinalIgnoreCase;
 static Dictionary<string,string> baseline=new Dictionary<string,string>(cmp);
 static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=67108864};
 static AutoResetEvent changed=new AutoResetEvent(false);
 static string rel(string p){return cmp.Equals(p,root.TrimEnd('\\'))?"":p.Substring(root.Length);}
 static string stamp(FileInfo f){return f.Length+":"+f.LastWriteTimeUtc.Ticks;}
 static Dictionary<string,Entry> cache=new Dictionary<string,Entry>(cmp);
 static string prev="";
 static bool retry=false;
 class Entry{
  public string file{get;set;} public string title{get;set;} public string artist{get;set;} public string aa{get;set;} public string album{get;set;} public string year{get;set;} public string genre{get;set;} public string composer{get;set;} public string label{get;set;} public string isrc{get;set;} public int num{get;set;} public int disc{get;set;} public int bits{get;set;} public int rate{get;set;} public double dur{get;set;}
  public string front{get;set;} public string back{get;set;} public string small{get;set;} public string stamp{get;set;}
  public string ext{get;set;} public string extBack{get;set;} public string extSmall{get;set;}
 }
 static int num(string s){int n;return Int32.TryParse(Regex.Match(s??"","[0-9]+").Value,out n)?n:0;}
 static int be(BinaryReader r){var b=r.ReadBytes(4);if(b.Length!=4)throw new EndOfStreamException();return b[0]<<24|b[1]<<16|b[2]<<8|b[3];}
 static string Store(byte[] data){
  if(data.Length<20)return null;
  string ext=data[0]==255&&data[1]==216?".jpg":data[0]==137&&data[1]==80?".png":data[0]==82&&data[1]==73?".webp":data[0]==71&&data[1]==73?".gif":null;
  if(ext==null)return null;
  string id;using(var h=SHA256.Create()){id=BitConverter.ToString(h.ComputeHash(data)).Replace("-","").Substring(0,32);}
  string path="artwork\\"+id+ext, full=home+path;
  if(!File.Exists(full))Atomic(full,data);
  string mini=full+".small.jpg";
  if(!File.Exists(mini)&&ext!=".webp"){
   try{using(var input=new MemoryStream(data))using(var img=Image.FromStream(input,false,false))using(var bmp=new Bitmap(560,560))using(var g=Graphics.FromImage(bmp))using(var output=new MemoryStream()){
    g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
    g.DrawImage(img,0,0,560,560);bmp.Save(output,ImageFormat.Jpeg);Atomic(mini,output.ToArray());
   }}catch{ }
  }
  return "@"+path;
 }
 static string Small(string path){return path!=null&&File.Exists(home+path.Substring(1)+".small.jpg")?path.Substring(1)+".small.jpg":null;}
 static void Atomic(string dest,byte[] buf){
  string tmp=dest+".tmp";File.WriteAllBytes(tmp,buf);
  if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
 }
 static Entry Read(FileInfo file){
  var e=new Entry{file=rel(file.FullName),stamp=stamp(file)};
  var tags=new Dictionary<string,string>(cmp);
  using(var f=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
  using(var r=new BinaryReader(f)){
   int magic=r.ReadInt32();
   if((magic&0xffffff)==0x334449){f.Position=6;int count=0;for(int k=0;k<4;k++)count=count*128+(r.ReadByte()&127);f.Position=10+count;magic=r.ReadInt32();}
   if(magic!=0x43614c66)throw new InvalidDataException();
   for(int k=0;k<1024;k++){
    int header=be(r),type=(header>>24)&127,size=header&0xffffff;long end=f.Position+size;
    if(end>f.Length)throw new EndOfStreamException();
    if(type==0&&size==34){
     f.Position+=10;ulong z=((ulong)(uint)be(r)<<32)|(uint)be(r);
     e.rate=(int)(z>>44);e.bits=(int)(z>>36&31)+1;
     if(e.rate==0)throw new InvalidDataException();e.dur=Math.Round((double)(z&0xfffffffffUL)/e.rate,3);
    }
    if(type==4&&size>=8){
     uint vendor=r.ReadUInt32();if(vendor>size-8)throw new InvalidDataException();f.Position+=vendor;
     int total=r.ReadInt32();
     for(int j=0;j<total&&f.Position+4<=end;j++){
      int len=r.ReadInt32();if(len<0||len>end-f.Position)break;if(len>65536){f.Position+=len;continue;}
      string s=Encoding.UTF8.GetString(r.ReadBytes(len));int split=s.IndexOf('=');
      if(split<=0)continue;string tag=s.Substring(0,split),val=s.Substring(split+1).Trim();
      if(val.Length==0||val.Length>3000)continue;
      if(!tags.ContainsKey(tag))tags[tag]=val;else if(cmp.Equals(tag,"artist")&&tags[tag].Length<200)tags[tag]+=", "+val;
     }
    }
    if(type==6&&size>=32){
     int which=be(r);
     if(which==3||which==4||which==0){
      int mime=be(r);if(mime>=0&&mime<=end-f.Position-24){
       f.Position+=mime;int desc=be(r);
       if(desc>=0&&desc<=end-f.Position-20){
        f.Position+=desc+16;int n=be(r);
        if(n>0&&n<=end-f.Position){
         string p=Store(r.ReadBytes(n));if(which==4)e.back=p;else if(which==3||e.front==null)e.front=p;
        }
       }
      }
     }
    }
    f.Position=end;if(header<0)break;
   }
   if(e.rate==0||f.Position>=f.Length)throw new InvalidDataException();
  }
  Func<string,string> get=key=>tags.ContainsKey(key)?tags[key]:null;
  e.small=Small(e.front);e.title=get("title");e.album=get("album");e.artist=get("artist");e.aa=get("albumartist")??get("album artist");
  e.year=Regex.Match(get("date")??get("year")??"",@"\d{4}").Value;e.genre=get("genre");e.composer=get("composer");e.isrc=get("isrc");e.label=get("label")??get("organization");e.num=num(get("tracknumber"));e.disc=num(get("discnumber"));
  return e;
 }
 static IEnumerable<FileInfo> Files(DirectoryInfo d){
  FileInfo[] files;DirectoryInfo[] folders;
  try{files=d.GetFiles();folders=d.GetDirectories();}
  catch(UnauthorizedAccessException){yield break;}
  catch(IOException){retry=true;yield break;}
  foreach(FileInfo file in files)if((file.Attributes&FileAttributes.ReparsePoint)==0&&!file.Name.StartsWith("._"))yield return file;
  foreach(DirectoryInfo sub in folders)if((sub.Attributes&FileAttributes.ReparsePoint)==0)
    foreach(var item in Files(sub))yield return item;
 }
 static readonly string[] exts={".jpg",".jpeg",".png",".webp",".gif"};
 static string FindArt(string d,List<FileInfo> pics,bool back){
  var dirs=new List<string>{d};
  if(Regex.IsMatch(Path.GetFileName(d),@"^(cd|disc|disk)\s*[\d]+",RegexOptions.IgnoreCase))dirs.Add(Path.GetDirectoryName(d));
  foreach(var folder in dirs){
   foreach(string sub in new[]{"","Artwork","Scans","Covers","Art","Cover","Booklet"}){
    string target=Path.Combine(folder,sub);
    var candidates=pics.Where(p=>cmp.Equals(p.DirectoryName,target)).ToArray();
    foreach(string rx in back?new[]{@"^(back|rear|back[ _-]?cover|cover[ _-]?back)$",@"\b(back|rear)\b"}:new[]{@"^(cover|front|folder|album|albumart|front[ _-]?cover|cover[ _-]?front)$",@"\bfront\b"}){
     var pic=candidates.FirstOrDefault(p=>Regex.IsMatch(Path.GetFileNameWithoutExtension(p.Name),rx,RegexOptions.IgnoreCase));
     if(pic!=null)return pic.FullName;
    }
    if(!back&&sub==""&&candidates.Length==1&&!Regex.IsMatch(candidates[0].Name,@"back|rear|disc|booklet|^cd\b|artist",RegexOptions.IgnoreCase))return candidates[0].FullName;
   }
  }return null;
 }
 static Dictionary<string,string> art=new Dictionary<string,string>(cmp);
 static string GetArt(string file){
  if(file==null)return null;
  var f=new FileInfo(file);if(f.Length>50000000)return null;
  string key=file+"|"+stamp(f);
  if(!art.ContainsKey(key))art[key]=Store(File.ReadAllBytes(file));
  return art[key];
 }
 static readonly Dictionary<string,string> hashes=new Dictionary<string,string>(cmp);
 static string PictureId(FileInfo f){
  string key=f.FullName+"|"+stamp(f),id;
  if(hashes.TryGetValue(key,out id))return id;
  using(var h=SHA256.Create())
  using(var stream=new FileStream(f.FullName,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
   id=BitConverter.ToString(h.ComputeHash(stream)).Replace("-","").Substring(0,32);
  }
  hashes[key]=id;
  return id;
 }
 static string AlbumDir(string d){
  if(Regex.IsMatch(Path.GetFileName(d),@"^(cd|disc|disk)\s*\d+(\b.*)?$",RegexOptions.IgnoreCase))return Path.GetDirectoryName(d);
  return d;
 }
 static Dictionary<string,List<string[]>> GalleryFiles(List<FileInfo> tracks,List<FileInfo> pics){
  var groups=new Dictionary<string,List<string[]>>(cmp);
  var folders=new HashSet<string>(tracks.Select(f=>AlbumDir(f.DirectoryName)),cmp);
  foreach(var f in pics){
   if(f.Length<20)continue;
   string stem=Path.GetFileNameWithoutExtension(f.Name);
   string dir=f.DirectoryName;
   var sub=Path.GetFileName(dir);
   if(Regex.IsMatch(sub,@"^(art|artwork|covers?|scans?|booklet|alternate covers?)$",RegexOptions.IgnoreCase))dir=Path.GetDirectoryName(dir);
   if(dir==null)continue;
   string group=AlbumDir(dir);
   if(!folders.Contains(group))continue;
   if(!Regex.IsMatch(stem,@"(?:^|[\s._(-])(?:front|cover|folder|albumart|album[ _-]art|back|rear|alternate|alt)(?=$|[\W_\d]|cover|front|back|art)",RegexOptions.IgnoreCase)
     && !Regex.IsMatch(sub,@"^(alternate covers?|covers?)$",RegexOptions.IgnoreCase))continue;
   if(Regex.IsMatch(stem,@"(?:frequency|spectrum|spectrogram|waveform|audiochecker|matrix|booklet|^cd\d*|^disc\d*)",RegexOptions.IgnoreCase))continue;
   try{
    string id=PictureId(f),folder=rel(group);
    List<string[]> list;
    if(!groups.TryGetValue(folder,out list))groups[folder]=list=new List<string[]>();
    list.Add(new[]{rel(f.FullName),id});
   }catch(IOException){retry=true;}catch(UnauthorizedAccessException){}
  }
  return groups;
 }
 static Dictionary<string,List<string>> ExtraArt(List<FileInfo> pics,bool disc){
  var result=new Dictionary<string,List<string>>(cmp);
  foreach(var f in pics){
   string folder=f.DirectoryName,sub=Path.GetFileName(folder);
   string name=Path.GetFileNameWithoutExtension(f.Name);
   bool isDisc=Regex.IsMatch(name,@"^(?:cd|disc|disk|media|medium)(?:\d|\b|_)",RegexOptions.IgnoreCase);
   if(isDisc!=disc)continue;
   if(!disc&&!Regex.IsMatch(name,@"^(?:booklet|page|insert|inlay|inside|liner)(?:\d|\b|_)",RegexOptions.IgnoreCase)
     &&!Regex.IsMatch(sub,"^booklet$",RegexOptions.IgnoreCase))continue;
   if(Regex.IsMatch(sub,"^(?:art|artwork|scans?|booklet|covers?)$",RegexOptions.IgnoreCase))folder=Path.GetDirectoryName(folder);
   if(folder==null||folder.Length<root.Length-1)continue;
   string group=AlbumDir(folder);
   if(group==null||group.Length<root.Length-1)continue;
   string key=rel(group);List<string> list;
   if(!result.TryGetValue(key,out list))result[key]=list=new List<string>();
   list.Add(rel(f.FullName));
  }
  return result;
 }
 static void Scan(){
  retry=false;
  var files=Files(new DirectoryInfo(root)).OrderBy(t=>t.FullName,cmp).ToList();
  var tracks=files.Where(f=>cmp.Equals(f.Extension,".flac")).ToList();
  var pics=files.Where(f=>exts.Contains(f.Extension,cmp)).ToList();
  var missing=new HashSet<string>(baseline.Keys.Where(p=>cmp.Equals(Path.GetExtension(p),".flac")),cmp);
  var entries=new List<Entry>();
  var knownArt=new Dictionary<string,string[]>(cmp);
  foreach(var g in tracks.GroupBy(f=>f.DirectoryName,cmp)){
   string d=g.Key;
   string front=FindArt(d,pics,false),back=FindArt(d,pics,true);
   bool changedArt=new[]{front,back}.Any(p=>p!=null&&(!baseline.ContainsKey(rel(p))||baseline[rel(p)]!=stamp(new FileInfo(p))));
   var extra=new List<Entry>();
   foreach(var f in g){
    string file=rel(f.FullName);missing.Remove(file);
    if(baseline.ContainsKey(file)&&baseline[file]==stamp(f))continue;
    Entry entry;
    if(!cache.TryGetValue(file,out entry)||entry.stamp!=stamp(f)){
     try{entry=Read(f);cache[file]=entry;}
     catch(IOException){retry=true;continue;}
     catch(InvalidDataException){continue;}
     catch(UnauthorizedAccessException){continue;}
    }
    extra.Add(entry);
   }
   if(changedArt||extra.Count>0){
    string a=null,b=null;
    try{a=GetArt(front);b=GetArt(back);}catch(IOException){retry=true;}catch(UnauthorizedAccessException){}
    if(changedArt)knownArt[rel(d)]=new[]{a,b,Small(a)};
    foreach(var t in extra){t.ext=a;t.extSmall=Small(a);t.extBack=b;entries.Add(t);}
   }
  }
  var payload=json.Serialize(new{added=entries,missing=missing.ToArray(),art=knownArt,covers=GalleryFiles(tracks,pics),book=ExtraArt(pics,false),discs=ExtraArt(pics,true)});
  if(payload==prev)return;
  Atomic(home+"library-live.json",Encoding.UTF8.GetBytes(payload));
  Atomic(home+"revision.txt",Encoding.UTF8.GetBytes(DateTime.UtcNow.Ticks.ToString()));
  prev=payload;
 }
 static void Event(object sender,FileSystemEventArgs e){changed.Set();}
 static void Main(string[] args){
  try{
   if(File.Exists(home+"music-root.txt"))root=Path.GetFullPath(File.ReadAllText(home+"music-root.txt").Trim()).TrimEnd('\\')+"\\";
   if(args.Length==2&&args[0]=="--test"){root=Path.GetFullPath(args[1]).TrimEnd('\\')+"\\";}
   Directory.CreateDirectory(home+"artwork");
   if(File.Exists(home+"baseline.tsv"))foreach(string s in File.ReadAllLines(home+"baseline.tsv")){
    var p=s.Split('\t');if(p.Length==2)baseline[p[0]]=p[1];}
   bool first;
   using(var m=new Mutex(true,@"Local\ibarLibrary_"+(args.Length>0?"Test":"Music"),out first)){
    if(!first)return;
    using(var fsw=new FileSystemWatcher(root)){
     fsw.IncludeSubdirectories=true;fsw.NotifyFilter=NotifyFilters.FileName|NotifyFilters.DirectoryName|NotifyFilters.LastWrite|NotifyFilters.Size;
     fsw.Changed+=Event;fsw.Created+=Event;fsw.Renamed+=Event;fsw.Deleted+=Event;fsw.Error+=(s,e)=>changed.Set();
     fsw.EnableRaisingEvents=true;
     while(true){
      try{Scan();}catch(Exception){if(args.Length>0){Environment.ExitCode=1;return;} retry=true;}
      if(args.Length>0)return;
      if(changed.WaitOne(retry?10000:180000)){
       var until=DateTime.UtcNow.AddSeconds(6);while(changed.WaitOne(900)&&DateTime.UtcNow<until){}
      }
     }
    }
   }
  }catch(Exception){Environment.ExitCode=1;}
 }
}
