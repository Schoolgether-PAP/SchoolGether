using System.Security.Cryptography;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using SchoolGether.Contracts.Conversations;

namespace SchoolGether.Web.Conversations;
public partial class ChatWorkspace
{
    byte[]? attachmentBytes;
    string? attachmentName, attachmentHash;
    long attachmentSize;
    bool attachmentPanel;
    bool MissingAttachment=>pending is not null && attachmentName is not null && attachmentBytes is null;
    void ToggleAttachments(){if(!busy)attachmentPanel=!attachmentPanel;}
    void RemoveAttachment(){if(busy || pending is not null)return;ClearAttachment();}
    void ClearAttachment(){attachmentBytes=null;attachmentName=attachmentHash=null;attachmentSize=0;attachmentPanel=false;}
    async Task ChooseAttachment(InputFileChangeEventArgs e)
    {
        if(busy || !Active(generation) || selected is null || pending is not null && !MissingAttachment)return;
        var file=e.File;error=null;
        if(file.Size is <=0 or >10*1024*1024){error=T("FileTooLarge");return;}
        if(file.Name.Length>180 || file.Name.Any(char.IsControl) || file.Name.IndexOfAny(['/', '\\', ':', '"'])>=0 || !new[]{".pdf",".docx",".xlsx",".pptx",".png",".jpg",".jpeg",".webp"}.Contains(Path.GetExtension(file.Name).ToLowerInvariant())){error=T("InvalidFile");return;}
        var g=generation;busy=true;
        try{
            await using var source=file.OpenReadStream(10*1024*1024,lifetime.Token);using var target=new MemoryStream();await source.CopyToAsync(target,lifetime.Token);
            if(!Active(g))return;
            var bytes=target.ToArray();var hash=Convert.ToHexString(SHA256.HashData(bytes));
            if(bytes.LongLength!=file.Size || MissingAttachment && (file.Name!=attachmentName || file.Size!=attachmentSize || hash!=attachmentHash)){error=T("SameFile");return;}
            attachmentBytes=bytes;attachmentName=file.Name;attachmentSize=file.Size;attachmentHash=hash;attachmentPanel=true;
        }catch(Exception ex) when(ex is IOException or OperationCanceledException){if(Active(g))error=T("InvalidFile");}
        finally{if(Active(g))busy=false;}
    }
    async Task DownloadAttachment(ConversationMessageResponse message)
    {
        if(busy || selected is null || message.File is null)return;var id=selected.Id;var g=generation;busy=true;error=null;
        try{
            var file=await Api.DownloadFileAsync(id,message.Id,lifetime.Token);if(!Active(g))return;
            using var content=new MemoryStream(file.Content);using var reference=new DotNetStreamReference(content);
            await using var download=await JS.InvokeAsync<IJSObjectReference>("import",lifetime.Token,"./support-download.js");
            await download.InvokeVoidAsync("download",lifetime.Token,message.File.Name,file.ContentType,reference);
        }catch{if(Active(g))error=T("DownloadFailure");}finally{if(Active(g))busy=false;}
    }
}
