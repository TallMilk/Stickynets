using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace Stickynets;
internal static class MermaidPreview
{
    public const string Version="12.3.0";
    public static bool ContainsDiagram(string markdown)=>Regex.IsMatch(markdown,@"(?im)^\s*```mermaid\s*$");
    public static void Open(Note note,string directory)
    {
        try {
            string file=Native.PhysicalPath(Write(note,directory));Process.Start(new ProcessStartInfo(file){UseShellExecute=true});
        }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception){Dialogs.Info("Could not open preview",ex.Message);}
    }
    public static string Write(Note note,string directory)
    {
        Directory.CreateDirectory(directory);string script=Path.Combine(directory,"mermaid-"+Version+".min.js");
        if(!File.Exists(script)) {
            using var resource=typeof(MermaidPreview).Assembly.GetManifestResourceStream("Stickynets.Mermaid.js")??throw new IOException("The bundled Mermaid renderer is missing.");
            using var output=File.Create(script);resource.CopyTo(output);
        }
        var diagrams=Regex.Matches(note.Markdown,@"(?ims)^\s*```mermaid\s*\r?\n(.*?)^\s*```\s*$").Select(m=>m.Groups[1].Value).ToArray();
        string payload=Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(diagrams)));
        string title=WebUtility.HtmlEncode(note.Title),name=WebUtility.HtmlEncode(Path.GetFileName(script));
        string html=$$"""
<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; script-src 'self' 'unsafe-inline'; style-src 'unsafe-inline'; img-src data:; font-src 'self'; connect-src 'none';">
<title>{{title}} · Stickynets</title>
<style>body{margin:0;background:#252832;color:#f3f3fa;font:16px system-ui,sans-serif}main{max-width:1100px;margin:50px auto;padding:0 24px}header{display:flex;gap:14px;align-items:center}header i{display:block;width:28px;height:28px;border-radius:8px;background:linear-gradient(140deg,#fff2a5,#fbe48a)}h1{font-size:28px;letter-spacing:-.6px}p{color:#a5a9ba;font-size:13px;line-height:1.7}section{background:#fbfaf5;border-radius:18px;margin:24px 0;padding:32px;overflow:auto;color:#20252e}pre{margin:0;white-space:pre-wrap}.error{font:13px ui-monospace,monospace;color:#9f2237}footer{font-size:12px;color:#a5a9ba;margin:30px 0}svg{max-width:100%;height:auto}</style>
</head><body><main><header><i></i><h1>{{title}}</h1></header><p>Complete Mermaid preview · rendered locally with Mermaid {{Version}}. No notes are uploaded.<br>Return to Stickynets to edit the source. Print this page to save a PDF.</p><div id="diagrams"></div><footer>Stickynets · a little space for your thoughts.</footer></main>
<script src="{{name}}"></script><script>
const sources=JSON.parse(new TextDecoder().decode(Uint8Array.from(atob('{{payload}}'),c=>c.charCodeAt(0))));
mermaid.initialize({startOnLoad:false,securityLevel:'strict',theme:'neutral',maxTextSize:100000});
(async()=>{for(const source of sources){const section=document.createElement('section'),pre=document.createElement('pre');pre.className='mermaid';pre.textContent=source;section.append(pre);document.querySelector('#diagrams').append(section);try{await mermaid.run({nodes:[pre]});}catch(error){pre.className='error';pre.textContent='This diagram could not be rendered.\n'+error.message+'\n\n'+source;} }document.body.dataset.rendered='true';})();
</script></body></html>
""";
        string path=Path.Combine(directory,"note-"+Guid.NewGuid().ToString("N")+".html");File.WriteAllText(path,html,Encoding.UTF8);return path;
    }
}
