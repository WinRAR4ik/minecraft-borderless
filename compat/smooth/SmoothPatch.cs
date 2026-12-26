using System;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
static class SmoothPatch {
    const string Stock="021C7AA1C31902A1327BB6FFE1932B7F3E88D5820C7375CBC1104B5BF909D2E5";
    const string Patched="B13F950FC7F0F7C39E86D06C1D5536B270FD7AB5EDDD1C3D53560602F34F00AD";
    static string Hash(string p){using(var s=File.OpenRead(p))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");}
    static bool Running(string file){
        foreach(var p in Process.GetProcessesByName("smooth")){
            using(p){try{if(string.Equals(p.MainModule.FileName,file,StringComparison.OrdinalIgnoreCase))return true;}catch{}}
        }return false;
    }
    static void Run(string file,string arguments){var p=Process.Start(new ProcessStartInfo(file,arguments){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(file)});if(p!=null)p.Dispose();}
    static void AtomicCopy(string source,string target){
        var temp=target+".patch-temp-"+Guid.NewGuid().ToString("N");File.Copy(source,temp);
        try{File.Replace(temp,target,null);}finally{if(File.Exists(temp))File.Delete(temp);}
    }
    [STAThread] static int Main(string[] args){
        bool test=Array.IndexOf(args,"--test-apply")>=0||Array.IndexOf(args,"--test-restore")>=0;
        bool restore=Array.IndexOf(args,"--restore")>=0||Array.IndexOf(args,"--test-restore")>=0;
        try{
            string folder=AppDomain.CurrentDomain.BaseDirectory;
            string target=Path.Combine(folder,"smooth.exe"), backup=Path.Combine(folder,"smooth.original-v0.5.0.exe"), payload=Path.Combine(folder,"smooth.minecraft-patched.exe");
            if(!File.Exists(target))throw new Exception("Place this patch package next to smooth.exe (the original Smooth v0.5.0 executable).");
            string current=Hash(target);
            if(!restore&&current==Patched){if(!test)MessageBox.Show("The Minecraft patch is already installed.");return 0;}
            if(restore&&current==Stock){if(!test)MessageBox.Show("The original Smooth is already installed.");return 0;}
            if(current!=(restore?Patched:Stock))throw new Exception("This executable does not match the supported official Smooth v0.5.0 build. No changes were made.");
            if(!File.Exists(payload)||Hash(payload)!=Patched)throw new Exception("The packaged patched executable is missing or damaged.");
            if(File.Exists(backup)&&Hash(backup)!=Stock)throw new Exception("An unexpected backup exists. Nothing was changed.");
            if(restore&&!File.Exists(backup))throw new Exception("Original backup is missing.");
            if(!test&&MessageBox.Show(restore?"Restore the original Smooth v0.5.0?":"Apply Minecraft borderless compatibility to Smooth v0.5.0? The original executable will be backed up; settings will not be changed.","Minecraft Borderless - Smooth patch",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return 2;
            bool running=Running(target);
            if(test&&running)throw new Exception("Test target is running.");
            if(running){Run(target,"--quit");for(int i=0;i<80&&Running(target);i++)Thread.Sleep(100);if(Running(target))throw new Exception("Smooth did not exit. Close it manually and retry. No executable changes were made.");}
            if(!restore&&!File.Exists(backup))File.Copy(target,backup);
            try{
                AtomicCopy(restore?backup:payload,target);
                if(Hash(target)!=(restore?Stock:Patched))throw new Exception("Replacement verification failed.");
            }catch{if(File.Exists(backup)&&Hash(backup)==Stock)AtomicCopy(backup,target);if(running)Run(target,"");throw;}
            if(running&&!test)Run(target,"");
            if(!test)MessageBox.Show(restore?"Original Smooth restored.":"Minecraft compatibility patch installed. Your settings are unchanged. Keep smooth.original-v0.5.0.exe for rollback.","Minecraft Borderless");
            return 0;
        }catch(Exception e){if(!test)MessageBox.Show(e.Message,"Patch not applied",MessageBoxButtons.OK,MessageBoxIcon.Warning);return 1;}
    }
}