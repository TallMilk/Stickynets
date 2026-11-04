using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Stickynets;
using Stickynets.Core;
internal static class FolderRedirectionTests
{
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern uint GetFinalPathNameByHandle(SafeFileHandle handle,StringBuilder path,uint size,uint flags);
 public static void Run()
 {
  string directory=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Stickynets-folder-test-"+Guid.NewGuid().ToString("N"));
  System.IO.Directory.CreateDirectory(directory);string file=System.IO.Path.Combine(directory,"path-probe.txt");System.IO.File.WriteAllText(file,"probe");
  try{
   var physical=new StringBuilder(32768);using(var stream=System.IO.File.OpenRead(file)){if(GetFinalPathNameByHandle(stream.SafeFileHandle,physical,(uint)physical.Capacity,0)==0)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());}
   string full=physical.ToString();if(full.StartsWith(@"\\?\UNC\"))full=@"\\"+full[8..];else if(full.StartsWith(@"\\?\"))full=full[4..];
   string expected=System.IO.Path.GetDirectoryName(full)!;var prepared=Controller.PrepareDataFolder(new Store(directory));
   if(!StringComparer.OrdinalIgnoreCase.Equals(expected,prepared.FileName))throw new Exception("Explorer was given the logical folder instead of the physical storage path");
  }finally{System.IO.File.Delete(file);System.IO.Directory.Delete(directory);}
 }
}
