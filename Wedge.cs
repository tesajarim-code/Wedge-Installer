using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Collections.Generic;

public sealed class Wedge {
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
#if SANDBOX_TEST
 static readonly string Cache=Path.Combine(root,"test-cache");
#else
 static readonly string Cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"AppData\LocalLow\Unity\ProjectMoon_LimbusCompany");
#endif
 readonly string ID,Name,FileName,Backup,Original,Modified,Patch,Previous,Previous11;
 string old,want,tmp;
 byte[] target,source,prior;
 bool needsChange;
 Wedge(string id,string name,string folder,string version,string original,string modified,string patch,string previous,string previous11) {
   ID=id;Name=name;Original=original;Modified=modified;Patch=patch;Previous=previous;Previous11=previous11;
   FileName=Path.Combine(Cache,folder,version,"__data");
   Backup=FileName+".wedge-"+ID+".original";
 }
 static Wedge[] Items() {return new Wedge[] {
  new Wedge("11116","奥提斯","5eba2016d563975f190015dc1bab2ec7","7c04bf947a5797556881a65f849c853c","ba8c06f2974705acc62b789cb9ae848df1c50f63ec1364f9a87c9b911c457616","9467397e6ca78ed1ee9c1f66d98b8e2d8e7915996bd6ff38f1cbce836bf2d67c","798fc7c7a65a4360d8cf3d6920312677ed663a8caedfbc240e65bb1ddd15ad9f","e0c32d6ee0382179bf7f879d65491dee0ca89878e5876e0d665d3d8319aaf4bc","5861ba7170da853fb412b1f539c20539fd5f6d13a6cdfdec76a11c59e100ad82"),
  new Wedge("11017","辛克莱","d2baf4050640a0fbc8de81c3637b468c","9b62776ea64842e12c152b1a4fe80a20","e006326fab5d4fb32f55477b4bb668aa3a71c87d5269b37087923843cc8a53ad","dc0c0b7bb79a8d5659356de91467cdc7a5292eb7df9931f4adc8a1fb613deebd","e280b91573f7e4f5a4403756755b3bb9a7f225a01446ec926b18baf0f119ac6f","4842696a29c044ac9d522aa7bec5712b75e97309f2c5dd8dd92a7318b4615835","dc0c0b7bb79a8d5659356de91467cdc7a5292eb7df9931f4adc8a1fb613deebd"),
  new Wedge("10316","堂吉诃德","ac41703fafe9f5910caf6b062f2c5234","68615822ca45068b205fd77ee6a0124c","2a515efdfc17644700f96a09bae1f805b76dd842b71aec850bf39734fa5c06cf","0683f5e16f59b1d4768a956faca73245f24644b9078db5d97946ed5407238f29","21440b4176a87702692c2dadcc4a0b79b3998898a4355b7ea3a8a81775e30df4","0dbbe2667418b2de2e5252e65e605585e681104bd3856444b737beccc18265b1","0683f5e16f59b1d4768a956faca73245f24644b9078db5d97946ed5407238f29"),
  new Wedge("10216","浮士德联动","302b370f7163ba12f0255b8463a8b78c","019fc06f3dc7f894d1525a91845aab20","c769bc5fc26ac5f45de8521a3bd998d2a86705612e1408d92a5b05164e93cbb0","0d92896bd24b211f891ba4610dcb6c155a2bdb4f751af7f3ce038e74892b998c","088afc5f5147967c076f5d5ad5e84be952a64f38556ffec03003e9b0d93adc31","c769bc5fc26ac5f45de8521a3bd998d2a86705612e1408d92a5b05164e93cbb0","0d92896bd24b211f891ba4610dcb6c155a2bdb4f751af7f3ce038e74892b998c"),
  new Wedge("11216","格里高尔联动","640a74651c0ab352b6517589a6a68b2f","f11a557fe4bc737f1f57b75773612ba1","44d98413fa9c5a1c17f371c694879cbd449130fb47e4c2da0e78ad36d93db020","0991da654ab77cc6d1a841131208df48a8834ef739f778fa420422187d43a300","7b6e0d2091cf7536177830e3fba0acf7f57d86481a66a9bae334aca2ca540db6","44d98413fa9c5a1c17f371c694879cbd449130fb47e4c2da0e78ad36d93db020","44d98413fa9c5a1c17f371c694879cbd449130fb47e4c2da0e78ad36d93db020"),
 };}
 static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
 static string HashFile(string f){return File.Exists(f)?Hash(File.ReadAllBytes(f)):"";}

 static void Check(bool ok,string why="补丁数据无法验证。"){if(!ok)throw new InvalidDataException(why);}
 static int Count(byte[] s,ref int p,int n){if(n==15){int b;do{b=s[p++];n+=b;}while(b==255);}return n;}
 static byte[] Unpack(byte[] s,int pos,int len,int size){
  int end=pos+len,w=0;Check(size==131072);
  byte[] r=new byte[size];
  while(pos<end){
   int tag=s[pos++],n=Count(s,ref pos,tag>>4);
   Buffer.BlockCopy(s,pos,r,w,n);pos+=n;w+=n;
   if(pos==end)break;
   int back=s[pos]+256*s[pos+1];pos+=2;Check(back>0 && back<=w);
   int cnt=4+Count(s,ref pos,tag&15);
   while(cnt-->0){r[w]=r[w-back];w++;}
  }
  Check(w==size&&pos==end);return r;
 }
 byte[] Build(byte[] source){
  Check(Hash(source)==Original,"缓存与本补丁不匹配。更新后请重新适配，或先检查是否装有其他外观。");
  byte[] patch=File.ReadAllBytes(Path.Combine(root,ID+".wpatch"));
  Check(Hash(patch)==Patch);
  using(var input=new BinaryReader(new MemoryStream(patch)))
  using(var output=new MemoryStream()){
   Check(Encoding.ASCII.GetString(input.ReadBytes(4))=="WDG1");
   for(;;){
    int cmd=input.ReadByte();if(cmd=='Z')break;
    int off=input.ReadInt32();
    if(cmd=='L'){byte[] block=input.ReadBytes(off);output.Write(block,0,block.Length);}
    else if(cmd=='R'){output.Write(source,off,input.ReadInt32());}
    else if(cmd=='D'){
     byte[] block=Unpack(source,off,input.ReadInt32(),input.ReadInt32());
     int start=input.ReadInt32(),n=input.ReadInt32(),count=input.ReadInt32();
     for(int i=0;i<count;i++){
      int ix=input.ReadInt32(),k=input.ReadInt32();Check(ix>=0&&ix+k<=n);
      Check(input.Read(block,start+ix,k)==k);
     }
     output.Write(block,start,n);
    } else throw new InvalidDataException();
   }
   byte[] result=output.ToArray();Check(Hash(result)==Modified);return result;
  }
 }
 static void SaveNew(string path,byte[] data){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  if(File.Exists(path)){Check(HashFile(path)==Hash(data),"同名文件已存在且内容不同，已停止。");return;}
  using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write))f.Write(data,0,data.Length);
 }

 void Prepare(string action) {
   old=HashFile(FileName);
   Check(old!="",ID+" 找不到适配版本的缓存，请核对游戏资源版本。");
   Check(old==Original||old==Modified||old==Previous||old==Previous11,ID+" 缓存与本版不兼容，可能已更新或使用了其他外观。");
   Console.WriteLine(ID+"  "+Name+"    "+(old==Original?"原版":old==Modified?"已安装 V1.5.4":old==Previous11?(Previous==Previous11?"已安装 V1.3":"已安装 V1.5.2"):"已安装 V1.3"));
   string bh=HashFile(Backup);
   if(action=="4"){if(old!=Original)Check(bh==Original,ID+" 缺少可用备份。");return;}
   bool restore=action=="3";want=restore?Original:Modified;
   needsChange=old!=want;
   if(restore&&!needsChange)return;
   if(old!=Original||bh!="")Check(bh==Original,ID+" 原版备份缺失或不匹配。");
   prior=File.ReadAllBytes(FileName);Check(Hash(prior)==old);
   source=old==Original?prior:File.ReadAllBytes(Backup);
   Check(Hash(source)==Original);
   if(action=="1"||needsChange)target=restore?source:Build(source);
 }
 void Stage() {
   if(!needsChange)return;
   if(old==Original)SaveNew(Backup,source);
   Check(HashFile(Backup)==Original,"原版备份校验失败。");
   tmp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
   SaveNew(tmp,target);Check(HashFile(tmp)==want,ID+" 临时文件校验失败。");
 }
 static void Closed(){
#if !SANDBOX_TEST
   Check(Process.GetProcessesByName("LimbusCompany").Length==0,"请完全退出游戏再安装或还原。");
#endif
 }
 static void Run(string action){
   var list=Items();bool write=action=="2"||action=="3";
   if(write)Closed();
   foreach(var x in list)x.Prepare(action);
   if(action=="4"){Console.WriteLine("五份缓存均能识别。");return;}
   if(action=="1"){
    foreach(var x in list)SaveNew(Path.Combine(root,"offline",x.ID,"__data"),x.target);
    Console.WriteLine("已在 offline 文件夹生成五份校验过的副本，游戏未改动。");return;
   }
   var done=new List<Wedge>();
   try{
    foreach(var x in list)x.Stage();
    Closed();
    foreach(var x in list){
     if(!x.needsChange)continue;
     Check(HashFile(x.FileName)==x.old&&HashFile(x.tmp)==x.want,"文件在操作期间发生变化。");
     File.Replace(x.tmp,x.FileName,null);
     done.Add(x);Check(HashFile(x.FileName)==x.want,x.ID+" 写入后校验失败。");
    }
    Console.WriteLine(action=="2"?"五份资源均已安装，已保留原版备份。":"五份资源均已还原。");
   }catch{
    done.Reverse();
    foreach(var x in done){
     try{
      Check(HashFile(x.FileName)==x.want&&HashFile(x.Backup)==x.Original);
      byte[] back=x.prior;
      SaveNew(x.tmp,back);
      Check(HashFile(x.tmp)==x.old);File.Replace(x.tmp,x.FileName,null);
      Check(HashFile(x.FileName)==x.old);
      Console.WriteLine(x.ID+" 已撤销本次变动。");
     }catch{Console.WriteLine(x.ID+" 自动撤销失败，请保留原版备份并检查该文件。");}
    }
    throw;
   }finally{
    foreach(var x in list)if(x.tmp!=null&&File.Exists(x.tmp)&&HashFile(x.tmp)==x.want)File.Delete(x.tmp);
   }
 }
 public static int Main(){
   int status=0;
   try{
    Console.WriteLine("楔子事务所   /   三人长枪外观 V1.5.4");
    Console.WriteLine("11116 奥提斯     11017 辛克莱     10316 堂吉诃德     10216 浮士德联动     11216 格里高尔联动");
    Console.WriteLine("仅适用于对应版本的 Windows 缓存。第三方外观可能带来账号风险。");
    Console.WriteLine();
    Console.WriteLine("1    生成离线副本，不更改游戏");
    Console.WriteLine("2    备份并安装三人外观或从 V1.3、V1.5.2 或 V1.5.3 升级");
    Console.WriteLine("3    恢复五份原版");
    Console.WriteLine("4    查看当前状态");
    Console.Write("输入编号并回车，其他输入退出   ");
    var a=Console.ReadLine();if(a!="1"&&a!="2"&&a!="3"&&a!="4")return 0;
    Run(a);
   }catch(Exception e){status=1;Console.WriteLine("已停止。"+e.Message);}
   Console.Write("按回车退出。");Console.ReadLine();return status;
 }
}
