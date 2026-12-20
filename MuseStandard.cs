using System.Diagnostics;
using System.Windows.Forms;
using System.IO;
using System;
using System.ComponentModel;
using System.Security.Principal;
using System.Runtime.InteropServices;
using System.Text;
public static class MuseStandard {
 [DllImport("kernel32.dll", SetLastError=true)] static extern IntPtr OpenProcess(uint access,bool inherit,int pid);
 [DllImport("advapi32.dll", SetLastError=true)] static extern bool OpenProcessToken(IntPtr p, uint a,out IntPtr t);
 [DllImport("advapi32.dll", SetLastError=true)] static extern bool GetTokenInformation(IntPtr t,int cls,IntPtr b,int n,out int r);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern int GetPackageFullName(IntPtr p, ref int n, StringBuilder s);
 static int Info(IntPtr t,int cls){
    int need=0;
    GetTokenInformation(t,cls,IntPtr.Zero,0,out need);
    IntPtr b=Marshal.AllocHGlobal(need);
    try{
      if(!GetTokenInformation(t,cls,b,need,out need)) throw new Win32Exception();
      
      if(cls==2){
        for(int i=0;i<Marshal.ReadInt32(b);i++){
          int offset=IntPtr.Size+i*IntPtr.Size*2;
          if(new SecurityIdentifier(Marshal.ReadIntPtr(b,offset)).Value=="S-1-5-32-544")return (Marshal.ReadInt32(b,offset+IntPtr.Size)&4)==4?1:0;
        }
        return 0;
      }
      if(cls==25) return int.Parse(new SecurityIdentifier(Marshal.ReadIntPtr(b)).Value.Substring(7));
      return Marshal.ReadInt32(b);
    } finally{Marshal.FreeHGlobal(b);}
 }
 [DllImport("advapi32.dll",SetLastError=true)] static extern bool CreateRestrictedToken(IntPtr t, uint flags,int a,IntPtr b,int c,IntPtr d,int e,IntPtr f,out IntPtr result);
 [DllImport("advapi32.dll",SetLastError=true)] static extern bool SetTokenInformation(IntPtr t,int c,IntPtr buf,int len);
 [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
 struct Startup {
   public int cb;
   public IntPtr reserved, desktop, title;
   public int x,y,w,h,cx,cy,fill,flags;
   public short show,count;
   public IntPtr reserved2,input,output,error;
 }
 [StructLayout(LayoutKind.Sequential)]
 struct Proc { public IntPtr process,thread; public int pid,tid; }
 [DllImport("advapi32.dll",SetLastError=true,CharSet=CharSet.Unicode)]
 static extern bool CreateProcessAsUserW(IntPtr token,string exe,StringBuilder cmd,IntPtr pa,IntPtr ta,bool inherit,uint flags,IntPtr env,string dir,ref Startup si,out Proc pi);
 static bool Standard(IntPtr token){
   return Info(token,25)==8192 && Info(token,20)==0 && Info(token,2)==0 && Info(token,26)==0;
 }
 // Use the account SID for new objects in this token instead of the disabled Administrators group.
 // This affects only the new token. No file, registry or system permissions are edited.
 static void SetUserDefaults(IntPtr t){
   int n;
   GetTokenInformation(t,6,IntPtr.Zero,0,out n);
   IntPtr input=Marshal.AllocHGlobal(n);
   try{
     if(!GetTokenInformation(t,6,input,n,out n))throw new Win32Exception();
     IntPtr ptr=Marshal.ReadIntPtr(input);
     if(ptr==IntPtr.Zero)throw new InvalidOperationException("令牌缺少默认访问控制列表。");
     byte[] bytes=new byte[(ushort)Marshal.ReadInt16(ptr,2)];
     Marshal.Copy(ptr,bytes,0,bytes.Length);
     var acl=new System.Security.AccessControl.RawAcl(bytes,0);
     using(WindowsIdentity me=WindowsIdentity.GetCurrent()){
       foreach(System.Security.AccessControl.GenericAce item in acl){
         var ace=item as System.Security.AccessControl.CommonAce;
         if(ace!=null && ace.AceQualifier==System.Security.AccessControl.AceQualifier.AccessAllowed &&
            ace.SecurityIdentifier.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid)) ace.SecurityIdentifier=me.User;
       }
     }
     bytes=new byte[acl.BinaryLength];acl.GetBinaryForm(bytes,0);
     IntPtr output=Marshal.AllocHGlobal(IntPtr.Size+bytes.Length);
     try{
       IntPtr data=IntPtr.Add(output,IntPtr.Size);
       Marshal.Copy(bytes,0,data,bytes.Length);Marshal.WriteIntPtr(output,data);
       if(!SetTokenInformation(t,6,output,IntPtr.Size+bytes.Length))throw new Win32Exception();
     }finally{Marshal.FreeHGlobal(output);}
   }finally{Marshal.FreeHGlobal(input);}
 }
 static void StartReduced(IntPtr t,bool test){
   IntPtr r;
   // LUA_TOKEN filters administrative groups and privileges. Change only the copy.
   if(!CreateRestrictedToken(t,4,0,IntPtr.Zero,0,IntPtr.Zero,0,IntPtr.Zero,out r))throw new Win32Exception();
   try{
     byte[] sid=new byte[12];new SecurityIdentifier("S-1-16-8192").GetBinaryForm(sid,0);
     int size=IntPtr.Size*2+sid.Length;
     IntPtr data=Marshal.AllocHGlobal(size);
     try{
       IntPtr addr=IntPtr.Add(data,IntPtr.Size*2);
       Marshal.Copy(sid,0,addr,sid.Length);
       Marshal.WriteIntPtr(data,addr);
       Marshal.WriteInt32(data,IntPtr.Size,0x20);
       if(!SetTokenInformation(r,25,data,size))throw new Win32Exception();
     }finally{Marshal.FreeHGlobal(data);}
     SetUserDefaults(r);
     if(!Standard(r))throw new Exception("无法生成普通权限令牌，已停止启动。");
     string path=Application.ExecutablePath;
     Startup si=new Startup();si.cb=Marshal.SizeOf(si);
     Proc pi;
     if(!CreateProcessAsUserW(r,path,new StringBuilder("\""+path+"\" --standard"+(test?" --check":"")),IntPtr.Zero,IntPtr.Zero,false,0,IntPtr.Zero,Path.GetDirectoryName(path),ref si,out pi))throw new Win32Exception();
     CloseHandle(pi.process); CloseHandle(pi.thread);
   }finally{CloseHandle(r);}
 }
 static bool StandardProcess(Process p) {
   IntPtr proc=OpenProcess(0x1000,false,p.Id), tok=IntPtr.Zero;
   if(proc==IntPtr.Zero)throw new Win32Exception();
   try{
     if(!OpenProcessToken(proc,8,out tok))throw new Win32Exception();
     return Standard(tok);
   }finally{if(tok!=IntPtr.Zero)CloseHandle(tok);CloseHandle(proc);}
 }
 [STAThread]
 static void Main(string[] args){
   bool test=Array.IndexOf(args,"--check")>=0;
   string report=Path.Combine(Application.StartupPath,"check.txt");
   try{
     IntPtr t;
     if(!OpenProcessToken(new IntPtr(-1),Array.IndexOf(args,"--standard")>=0?8u:0x8bu,out t)) throw new Win32Exception();
     try{
       if(!Standard(t)){
         if(Array.IndexOf(args,"--standard")>=0 || Info(t,25)<8192) throw new Exception("启动器未能以普通权限运行。");
         StartReduced(t,test);return;
       }
       if(test){File.WriteAllText(report,"Medium Elevated=0 AdminEnabled=False UIAccess=0");return;}
     }finally{CloseHandle(t);}
     foreach(Process p in Process.GetProcessesByName("Muse.Root")){
       using(p){
         if(p.SessionId==Process.GetCurrentProcess().SessionId && !StandardProcess(p)){
           throw new Exception("Muse 仍以其他权限在后台运行。请从系统托盘退出 Muse，再双击此快捷方式。");
         }
       }
     }
     MuseActivation.Launch();
   }catch(Exception e){
     if(test) File.WriteAllText(report,e.ToString());
     else MessageBox.Show(e.Message,"Muse（普通权限）",MessageBoxButtons.OK,MessageBoxIcon.Information);
   }
 }
}
[ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IApplicationActivationManager {
 [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)]string id,[MarshalAs(UnmanagedType.LPWStr)]string args,uint flags,out uint pid);
}
public static class MuseActivation {
 public static uint Launch(){
   IApplicationActivationManager m=(IApplicationActivationManager)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")));
   uint pid;
   Marshal.ThrowExceptionForHR(m.ActivateApplication("Facebook.Muse_8xx8rvfyw5nnt!App",null,2,out pid));
   return pid;
 }
}




