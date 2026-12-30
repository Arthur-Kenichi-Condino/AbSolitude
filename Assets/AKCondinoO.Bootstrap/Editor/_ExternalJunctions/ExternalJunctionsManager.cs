using Microsoft.Win32.SafeHandles;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEditor;
using UnityEngine;
namespace AKCondinoO.EditorTools.ExternalJunctions{
    public static class ExternalJunctionManager{
     private static string projectRoot{
      get{
       string assetsPath=Application.dataPath;
       return Directory.GetParent(assetsPath).FullName;
      }
     }
        public enum JunctionState{
         Missing,EmptyDirectory,Correct,Incorrect,Conflict
        }
        public static bool CreateJunction(
         ExternalJunctionSettings.JunctionEntry entry,
         out string error
        ){
         return CreateJunction(entry,out error,out _);
        }
        public static bool CreateJunction(
         ExternalJunctionSettings.JunctionEntry entry,
         out string error,
         out bool wasCreated
        ){
         wasCreated=false;
         error=null;
         if(Application.platform!=RuntimePlatform.WindowsEditor){
          error="junction creation is only supported on Windows.";
          return false;
         }
         if(!TryPrepareEntry(
          entry,
          out string linkPath,
          out string targetPath,
          out error
         ))return false;
         //  Prevent cmd.exe environment-variable expansion.
         if(linkPath.Contains("%")||targetPath.Contains("%")){
          error="junction paths cannot contain '%':cmd.exe expansion is unsafe.";
          return false;
         }
         JunctionState state=DoInspectJunction(
          linkPath,
          targetPath,
          out error
         );
         if(state==JunctionState.Correct)return true;
         if(state!=JunctionState.Missing&&
            state!=JunctionState.EmptyDirectory){
          if(string.IsNullOrEmpty(error))
           error="junction cannot be created:current state:"+state;
          return false;
         }
         if(state==JunctionState.EmptyDirectory){
          try{
           Directory.Delete(linkPath,false);
          }catch(Exception exception){
           error="could not remove empty link directory:"+exception.Message;
           return false;
          }
          if(TryGetPathAttributes(
           linkPath,
           out _,
           out int win32Error
          )){
           error="link path still exists after removing empty directory:"+linkPath;
           return false;
          }
          if(win32Error!=2&&win32Error!=3){
           error="could not verify link removal:"+linkPath+
            ":Win32 error:"+win32Error;
           return false;
          }
         }
         ProcessStartInfo startInfo=new(){
          FileName="cmd.exe",
          Arguments="/d /c mklink /J \""+linkPath+"\" \""+targetPath+"\"",
          UseShellExecute=false,
          CreateNoWindow=true,
          RedirectStandardOutput=true,
         };
         try{
          using(Process process=Process.Start(startInfo)){
           if(process==null){
            error="could not start cmd.exe.";
            return false;
           }
           string output=process.StandardOutput.ReadToEnd();
           process.WaitForExit();
           if(process.ExitCode!=0){
            state=DoInspectJunction(
             linkPath,
             targetPath,
             out string inspectError
            );
            if(state==JunctionState.Correct)return true;
            error="mklink failed with exit code:"+process.ExitCode+
             "\n"+output+
             "\njunction state after failure:"+state+
             (string.IsNullOrEmpty(inspectError)?"":"\n"+inspectError);
            return false;
           }
          }
         }catch(Exception exception){
          error="could not execute mklink:"+exception.Message;
          return false;
         }
         state=DoInspectJunction(linkPath,targetPath,out error);
         if(state!=JunctionState.Correct){
          if(string.IsNullOrEmpty(error))
           error="junction creation could not be verified:state:"+state;
          return false;
         }
         wasCreated=true;
         return true;
        }
        public static bool IsValidEntry(
         ExternalJunctionSettings.JunctionEntry entry,
         out string linkPath,
         out string targetPath,
         out string error
        ){
         return TryPrepareEntry(
          entry,
          out linkPath,
          out targetPath,
          out error
         );
        }
        private static bool TryPrepareEntry(
         ExternalJunctionSettings.JunctionEntry entry,
         out string linkPath,
         out string targetPath,
         out string error
        ){
         linkPath=null;
         targetPath=null;
         error=null;
         if(entry==null){
          error="junction entry is null.";
          return false;
         }
         if(string.IsNullOrWhiteSpace(entry.name)){
          error="junction name is empty.";
          return false;
         }
         if(!TryResolvePath(entry.linkPath,out linkPath)){
          error="invalid or unsafe junction link path:"+entry.linkPath;
          return false;
         }
         if(!TryResolvePath(entry.targetPath,out targetPath)){
          error="invalid or unsafe junction target path:"+entry.targetPath;
          return false;
         }
         if(string.Equals(linkPath,targetPath,StringComparison.OrdinalIgnoreCase)){
          error="junction link and target paths are identical.";
          return false;
         }
         if(!Directory.Exists(targetPath)){
          error="junction target directory does not exist:"+targetPath;
          return false;
         }
         if(!HasSafeDirectoryChain(linkPath,false,out error))
          return false;
         if(!HasSafeDirectoryChain(targetPath,true,out error))
          return false;
         return true;
        }
        public static JunctionState InspectJunction(
         string linkPath,
         string targetPath,
         out string error
        ){
         error=null;
         if(Application.platform!=RuntimePlatform.WindowsEditor){
          error="junction inspection is only supported on Windows.";
          return JunctionState.Conflict;
         }
         if(string.IsNullOrWhiteSpace(linkPath)||
            string.IsNullOrWhiteSpace(targetPath)){
          error="link or target path is empty.";
          return JunctionState.Conflict;
         }
         if(!TryResolvePath(linkPath,out string absoluteLink)){
          error="invalid link path:"+linkPath;
          return JunctionState.Conflict;
         }
         if(!TryResolvePath(targetPath,out string absoluteTarget)){
          error="invalid target path:"+targetPath;
          return JunctionState.Conflict;
         }
         if(!Directory.Exists(absoluteTarget)){
          error="target directory does not exist:"+absoluteTarget;
          return JunctionState.Conflict;
         }
         if(!HasSafeDirectoryChain(absoluteLink,false,out error))
          return JunctionState.Conflict;
         if(!HasSafeDirectoryChain(absoluteTarget,true,out error))
          return JunctionState.Conflict;
         return DoInspectJunction(
          absoluteLink,
          absoluteTarget,
          out error
         );
        }
        private static JunctionState DoInspectJunction(
         string absoluteLink,
         string absoluteTarget,
         out string error
        ){
         error=null;
         if(!TryGetPathAttributes(
          absoluteLink,
          out FileAttributes linkAttributes,
          out int win32Error
         )){
          if(win32Error==2||win32Error==3)
           return JunctionState.Missing;
          error="could not inspect link:"+absoluteLink+
           ":Win32 error:"+win32Error;
          return JunctionState.Conflict;
         }
         if((linkAttributes&FileAttributes.Directory)==0){
          error="link path exists but is not a directory:"+absoluteLink;
          return JunctionState.Conflict;
         }
         if((linkAttributes&FileAttributes.ReparsePoint)==0){
          try{
           using(IEnumerator<string>enumerator=
            Directory.EnumerateFileSystemEntries(absoluteLink).GetEnumerator()
           ){
            if(!enumerator.MoveNext())
             return JunctionState.EmptyDirectory;
           }
          }catch(Exception exception){
           error="could not inspect link directory:"+exception.Message;
           return JunctionState.Conflict;
          }
          error="link path is an existing non-empty directory:"+absoluteLink;
          return JunctionState.Conflict;
         }
         if(!TryGetJunctionTarget(absoluteLink,out string actualTarget,out error))
          return JunctionState.Conflict;
         string expectedTarget=Path.GetFullPath(absoluteTarget);
         if(string.Equals(
          actualTarget.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar),
          expectedTarget.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar),
          StringComparison.OrdinalIgnoreCase
         )){
          return JunctionState.Correct;
         }
         error="junction points to an unexpected target:"+actualTarget;
         return JunctionState.Incorrect;
        }
     private const string gitIgnoreBegin="#  BEGIN AUTO-GENERATED EXTERNAL JUNCTIONS";
     private const string gitIgnoreEnd="#  END AUTO-GENERATED EXTERNAL JUNCTIONS";
        public static bool UpdateGitIgnore(
         ExternalJunctionSettings settings,
         out string error
        ){
         error=null;
         if(settings==null){
          error="ExternalJunctionSettings is null.";
          return false;
         }
         try{
          string gitIgnorePath=Path.Combine(projectRoot,".gitignore");
          string originalContent=File.Exists(gitIgnorePath)
           ?File.ReadAllText(gitIgnorePath)
           :string.Empty;
          string newline=originalContent.Contains("\r\n")?"\r\n":"\n";
          if(!TryBuildGitIgnoreSection(
           settings,
           newline,
           out string generatedContent,
           out error
          ))return false;
          int beginIndex=originalContent.IndexOf(gitIgnoreBegin,StringComparison.Ordinal);
          int endIndex=originalContent.IndexOf(gitIgnoreEnd,StringComparison.Ordinal);
          if(beginIndex>=0&&!IsStandaloneLine(
           originalContent,beginIndex,gitIgnoreBegin.Length
           )){
           error="begin marker is not on a standalone line.";
           return false;
          }
          if(endIndex>=0&&!IsStandaloneLine(
           originalContent,endIndex,gitIgnoreEnd.Length
           )){
           error="end marker is not on a standalone line.";
           return false;
          }
          if(beginIndex>=0&&
             originalContent.IndexOf(
              gitIgnoreBegin,
              beginIndex+gitIgnoreBegin.Length,
              StringComparison.Ordinal
             )>=0){
           error="multiple begin markers in .gitignore.";
           return false;
          }
          if(endIndex>=0&&
             originalContent.IndexOf(
              gitIgnoreEnd,
              endIndex+gitIgnoreEnd.Length,
              StringComparison.Ordinal
             )>=0){
           error="multiple end markers in .gitignore.";
           return false;
          }
          if((beginIndex<0)!=(endIndex<0)){
           error="incomplete managed section in .gitignore.";
           return false;
          }
          if(beginIndex>=0&&endIndex<beginIndex){
           error="invalid managed section order in .gitignore.";
           return false;
          }
          string updatedContent;
          if(beginIndex>=0){
           endIndex+=gitIgnoreEnd.Length;
           updatedContent=
            originalContent.Substring(0,beginIndex)+
            generatedContent+
            originalContent.Substring(endIndex);
          }else{
           updatedContent=originalContent;
           if(updatedContent.Length>0&&!updatedContent.EndsWith("\n")&&!updatedContent.EndsWith("\r"))
            updatedContent+=newline;
           updatedContent+=generatedContent;
          }
          if(updatedContent==originalContent)return true;
          File.WriteAllText(gitIgnorePath,updatedContent);
          return true;
         }catch(Exception exception){
          error="could not update .gitignore: "+exception.Message;
          return false;
         }
        }
        private static bool TryBuildGitIgnoreSection(
         ExternalJunctionSettings settings,
         string newline,
         out string content,
         out string error
        ){
         content=null;
         error=null;
         System.Text.StringBuilder builder=new();
         builder.Append(gitIgnoreBegin).Append(newline);
         foreach(ExternalJunctionSettings.JunctionEntry entry in settings.junctionsList){
          if(entry==null||!entry.enabled||!entry.addToGitIgnore)continue;
          if(!TryResolvePath(entry.linkPath,out string absolutePath)){
           error="invalid junction link path in .gitignore settings:"+
            entry.linkPath;
           return false;
          }
          string relativePath=Path.GetRelativePath(projectRoot,absolutePath);
          relativePath=relativePath.Replace('\\','/').TrimEnd('/');
          builder.Append('/').Append(relativePath).Append('/').Append(newline);
         }
         builder.Append(gitIgnoreEnd);
         content=builder.ToString();
         return true;
        }
        private static bool IsStandaloneLine(
         string content,
         int index,
         int length
        ){
         if(index<0)return false;
         int end=index+length;
         bool validStart=index==0||
          content[index-1]=='\n'||
          content[index-1]=='\r';
         bool validEnd=end==content.Length||
          content[end]=='\r'||
          content[end]=='\n';
         return validStart&&validEnd;
        }
        public static bool TryResolvePath(
         string relativePath,
         out string absolutePath
        ){
         absolutePath=null;
         if(string.IsNullOrWhiteSpace(relativePath))return false;
         try{
          if(Path.IsPathRooted(relativePath))return false;
          string normalizedPath=relativePath
           .Replace('\\',Path.DirectorySeparatorChar)
           .Replace('/',Path.DirectorySeparatorChar);
          string root=Path.GetFullPath(projectRoot)
           .TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
          string resolvedPath=Path.GetFullPath(
           Path.Combine(root,normalizedPath)
          );
          string rootPrefix=root+Path.DirectorySeparatorChar;
          if(!resolvedPath.StartsWith(
           rootPrefix,
           StringComparison.OrdinalIgnoreCase
          ))return false;
          absolutePath=resolvedPath;
          return true;
         }catch(ArgumentException){
          return false;
         }catch(NotSupportedException){
          return false;
         }catch(PathTooLongException){
          return false;
         }catch(System.Security.SecurityException){
          return false;
         }
        }
        private static bool HasSafeDirectoryChain(
         string absolutePath,
         bool includeFinalDirectory,
         out string error
        ){
         error=null;
         string relativePath=Path.GetRelativePath(projectRoot,absolutePath);
         string currentPath=projectRoot;
         string[]parts=relativePath.Split(
          Path.DirectorySeparatorChar,
          Path.AltDirectorySeparatorChar
         );
         int count=includeFinalDirectory?parts.Length:parts.Length-1;
         for(int i=0;i<count;i++){
          currentPath=Path.Combine(currentPath,parts[i]);
          if(!TryGetPathAttributes(
           currentPath,
           out FileAttributes attributes,
           out int win32Error
          )){
           error="could not inspect directory:"+currentPath+
            ":Win32 error:"+win32Error;
           return false;
          }
          if((attributes&FileAttributes.Directory)==0||
             (attributes&FileAttributes.ReparsePoint)!=0){
           error="unsafe directory in path:"+currentPath;
           return false;
          }
         }
         return true;
        }
        private static bool TryGetJunctionTarget(
         string linkPath,
         out string targetPath,
         out string error
        ){
         targetPath=null;
         error=null;
         using(SafeFileHandle handle=CreateFile(
          linkPath,
          GENERIC_READ,
          FILE_SHARE_READ|FILE_SHARE_WRITE|FILE_SHARE_DELETE,
          IntPtr.Zero,
          OPEN_EXISTING,
          FILE_FLAG_OPEN_REPARSE_POINT|FILE_FLAG_BACKUP_SEMANTICS,
          IntPtr.Zero
         )){
          if(handle.IsInvalid){
           error="CreateFile failed:Win32 error:"+Marshal.GetLastWin32Error();
           return false;
          }
          byte[]buffer=new byte[16*1024];
          if(!DeviceIoControl(
           handle,
           FSCTL_GET_REPARSE_POINT,
           IntPtr.Zero,
           0,
           buffer,
           (uint)buffer.Length,
           out uint bytesReturned,
           IntPtr.Zero
          )){
           error="DeviceIoControl failed:Win32 error:"+Marshal.GetLastWin32Error();
           return false;
          }
          if(bytesReturned<16){
           error="invalid reparse data.";
           return false;
          }
          uint tag=BitConverter.ToUInt32(buffer,0);
          if(tag!=IO_REPARSE_TAG_MOUNT_POINT){
           error="the reparse point is not a directory junction.";
           return false;
          }
          ushort reparseDataLength=BitConverter.ToUInt16(buffer,4);
          if(reparseDataLength<8||
             reparseDataLength+8>bytesReturned){
           error="invalid reparse data length.";
           return false;
          }
          ushort substituteOffset=BitConverter.ToUInt16(buffer,8);
          ushort substituteLength=BitConverter.ToUInt16(buffer,10);
          int pathBufferOffset=16;
          int pathBufferLength=reparseDataLength-8;
          if(substituteLength==0||
             (substituteLength&1)!=0||
             substituteOffset>pathBufferLength||
             substituteLength>pathBufferLength-substituteOffset){
           error="invalid junction target data.";
           return false;
          }
          int start=pathBufferOffset+substituteOffset;
          string substitute=Encoding.Unicode.GetString(
           buffer,
           start,
           substituteLength
          );
          if(substitute.StartsWith(@"\??\UNC\",StringComparison.OrdinalIgnoreCase))
           substitute=@"\\"+substitute.Substring(8);
          else if(substitute.StartsWith(@"\??\",StringComparison.OrdinalIgnoreCase))
           substitute=substitute.Substring(4);
          try{
           targetPath=Path.GetFullPath(substitute);
           return true;
          }catch(Exception exception){
           error="invalid resolved junction target:"+exception.Message;
           return false;
          }
         }
        }
     private const uint FSCTL_GET_REPARSE_POINT=0x000900A8;
     private const uint IO_REPARSE_TAG_MOUNT_POINT=0xA0000003;
     private const uint GENERIC_READ=0x80000000;
     private const uint FILE_SHARE_READ=0x00000001;
     private const uint FILE_SHARE_WRITE=0x00000002;
     private const uint FILE_SHARE_DELETE=0x00000004;
     private const uint OPEN_EXISTING=3;
     private const uint FILE_FLAG_OPEN_REPARSE_POINT=0x00200000;
     private const uint FILE_FLAG_BACKUP_SEMANTICS=0x02000000;
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        private static extern SafeFileHandle CreateFile(
         string fileName,
         uint desiredAccess,
         uint shareMode,
         IntPtr securityAttributes,
         uint creationDisposition,
         uint flagsAndAttributes,
         IntPtr templateFile
        );
        [DllImport("kernel32.dll",SetLastError=true)]
        [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeviceIoControl(
         SafeFileHandle device,
         uint controlCode,
         IntPtr inputBuffer,
         uint inputBufferSize,
         [Out]byte[]outputBuffer,
         uint outputBufferSize,
         out uint bytesReturned,
         IntPtr overlapped
        );

        private static bool TryGetPathAttributes(
         string path,
         out FileAttributes attributes,
         out int win32Error
        ){
         attributes=0;
         win32Error=0;
         using(SafeFileHandle handle=CreateFile(
          path,
          0,
          FILE_SHARE_READ|FILE_SHARE_WRITE|FILE_SHARE_DELETE,
          IntPtr.Zero,
          OPEN_EXISTING,
          FILE_FLAG_OPEN_REPARSE_POINT|FILE_FLAG_BACKUP_SEMANTICS,
          IntPtr.Zero
         )){
          if(handle.IsInvalid){
           win32Error=Marshal.GetLastWin32Error();
           return false;
          }
          if(!GetFileInformationByHandleEx(
           handle,
           FILE_INFO_BY_HANDLE_CLASS.FileBasicInfo,
           out FILE_BASIC_INFO info,
           (uint)Marshal.SizeOf(typeof(FILE_BASIC_INFO))
          )){
           win32Error=Marshal.GetLastWin32Error();
           return false;
          }
          attributes=(FileAttributes)info.FileAttributes;
          return true;
         }
        }
        private enum FILE_INFO_BY_HANDLE_CLASS{
         FileBasicInfo=0
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct FILE_BASIC_INFO{
         public long CreationTime;
         public long LastAccessTime;
         public long LastWriteTime;
         public long ChangeTime;
         public uint FileAttributes;
        }
        [DllImport("kernel32.dll",SetLastError=true)]
        [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetFileInformationByHandleEx(
         SafeFileHandle file,
         FILE_INFO_BY_HANDLE_CLASS fileInformationClass,
         out FILE_BASIC_INFO fileInformation,
         uint bufferSize
        );
    }
}