using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

public static class TVFilter {
 const string Package="uBlock0_1.78.2.chromium.zip";
 const string Digest="2473A5C2DEA1258DF5E509A0AE952D605C970CEAA22170E9E6E3E01FD97A8863";
 static string Prepare(string root,string storage) {
  string target=Path.Combine(storage,"Extensions","ubo-"+Digest.Substring(0,12));
  string extension=Path.Combine(target,"uBlock0.chromium");
  using(var zip=File.OpenRead(Path.Combine(root,Package)))
  using(var sha=SHA256.Create()){
   if(BitConverter.ToString(sha.ComputeHash(zip)).Replace("-","")!=Digest)throw new InvalidDataException("Unexpected uBlock Origin package");
   if(!Directory.Exists(target)){
    string staging=target+"-"+Guid.NewGuid().ToString("N");
    Directory.CreateDirectory(staging);
    zip.Position=0;
    using(var archive=new ZipArchive(zip,ZipArchiveMode.Read))archive.ExtractToDirectory(staging);
    Directory.Move(staging,target);
   }
  }
  if(!File.Exists(Path.Combine(extension,"manifest.json")))throw new InvalidDataException("Extension manifest missing");
  return extension;
 }
 public static async Task<CoreWebView2BrowserExtension> Enable(CoreWebView2Profile profile,string root,string storage){
  var path=await Task.Run(()=>Prepare(root,storage));
  var ext=await profile.AddBrowserExtensionAsync(path);
  if(!ext.IsEnabled)await ext.EnableAsync(true);
  if(!ext.IsEnabled||ext.Name!="uBlock Origin")throw new InvalidOperationException("uBlock Origin unavailable");
  return ext;
 }
}
