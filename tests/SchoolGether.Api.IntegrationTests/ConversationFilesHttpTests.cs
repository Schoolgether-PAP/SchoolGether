using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SchoolGether.Domain.Conversations;
namespace SchoolGether.Api.IntegrationTests;
public sealed class ConversationFilesHttpTests
{
    [Fact]
    public async Task Private_attachment_is_atomic_idempotent_validated_and_recipient_only()
    {
        var root = Path.Combine(Path.GetTempPath(), "schoolgether-chat-test-" + Guid.NewGuid().ToString("N"));
        var failure=new AttachmentFailure();var commitFailure=new AttachmentCommitFailure();
        await using var seed = new IdentityFactory(interceptors:[failure,commitFailure]); await seed.SeedAsync();
        using var factory = seed.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string,string?> { ["LearningFiles:Enabled"]="true", ["LearningFiles:Root"]=root })));
        using var client=factory.CreateClient();
        try
        {
            await AcademicCourseTests.Login(client,"admin-a@example.test");
            await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/identity/users",new {Email="chat-files@example.test",Password=IdentityFactory.Password,Name="Destinatário",Role="Teacher"}),HttpStatusCode.Created);
            await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/identity/users",new {Email="chat-stranger@example.test",Password=IdentityFactory.Password,Name="Outro",Role="Teacher"}),HttpStatusCode.Created);
            await AcademicCourseTests.Login(client,"teacher-a@example.test");
            var recipients=await AcademicCourseTests.Read(await client.GetAsync("/api/v1/conversations/recipients"));
            // Two teachers in the same institution may communicate without class assignments.
            var other=recipients.GetProperty("items").EnumerateArray().Single(x=>x.GetProperty("name").GetString()=="Destinatário");
            var id=(await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/conversations",new {RecipientId=other.GetProperty("id").GetInt32(),ClientId=Guid.NewGuid()}))).GetProperty("id").GetInt32();
            var key=Guid.NewGuid();
            async Task<HttpResponseMessage> Send(Guid k,byte[]? bytes=null,string text="")
            { using var body=new MultipartFormDataContent(); body.Add(new StringContent(k.ToString()),"clientId");body.Add(new StringContent(text),"text"); body.Add(new ByteArrayContent(bytes??LearningMaterialFilesHttpTests.Pdf),"file","ficha.pdf");return await client.PostAsync($"/api/v1/conversations/{id}/messages/file",body); }
            failure.Key=key;
            Assert.Equal(HttpStatusCode.InternalServerError,(await Send(key)).StatusCode);
            Assert.Empty(Directory.GetFiles(root));failure.Key=Guid.Empty;
            // A successful SQL commit followed by a transport exception must retain
            // its private file until a receipt-aware retry resolves the outcome.
            commitFailure.Key=key;
            Assert.Equal(HttpStatusCode.InternalServerError,(await Send(key)).StatusCode);
            Assert.Single(Directory.GetFiles(root));commitFailure.Key=Guid.Empty;
            var sent=await AcademicCourseTests.Read(await Send(key)); var messageId=sent.GetProperty("id").GetInt32();
            Assert.Equal("",sent.GetProperty("text").GetString());Assert.Equal("ficha.pdf",sent.GetProperty("file").GetProperty("name").GetString());
            Assert.Equal(messageId,(await AcademicCourseTests.Read(await Send(key))).GetProperty("id").GetInt32());
            Assert.Equal(HttpStatusCode.Conflict,(await Send(key,text:"changed")).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict,(await Send(key,"%PDF-changed"u8.ToArray())).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await Send(Guid.NewGuid(),"fake"u8.ToArray())).StatusCode);
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge,(await Send(Guid.NewGuid(),new byte[10*1024*1024+1])).StatusCode);
            Assert.Single((await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/conversations/{id}/messages"))).EnumerateArray());
            Assert.Single(Directory.GetFiles(root));
            using(var scope=factory.Services.CreateScope())
            {
                var usage=scope.ServiceProvider.GetRequiredService<SchoolGether.Application.Conversations.IConversationFileUsageDirectory>();
                Assert.Equal(LearningMaterialFilesHttpTests.Pdf.Length,await usage.UsageAsync(seed.InstitutionA,default));
                var stored=await scope.ServiceProvider.GetRequiredService<SchoolGether.Infrastructure.Persistence.SchoolGetherDbContext>().ConversationMessages.IgnoreQueryFilters().SingleAsync();
                Assert.True(await usage.IsReferencedAsync(stored.FileKey!,default));
                File.SetLastWriteTimeUtc(Path.Combine(root,stored.FileKey!),DateTime.UtcNow.AddDays(-2));
                Assert.Equal(0,await scope.ServiceProvider.GetRequiredService<SchoolGether.Infrastructure.Learning.LearningFileCleanup>().RunOnceAsync(default));
            }
            var download=await client.GetAsync($"/api/v1/conversations/{id}/messages/{messageId}/file");Assert.Equal(LearningMaterialFilesHttpTests.Pdf,await download.Content.ReadAsByteArrayAsync());
            Assert.Equal(HttpStatusCode.Conflict,(await client.PostAsJsonAsync($"/api/v1/conversations/{id}/messages",new {ClientId=key,Text="different"})).StatusCode);
            await AcademicCourseTests.Login(client,"chat-files@example.test");
            Assert.Equal(LearningMaterialFilesHttpTests.Pdf,await (await client.GetAsync($"/api/v1/conversations/{id}/messages/{messageId}/file")).Content.ReadAsByteArrayAsync());
            await AcademicCourseTests.Login(client,"chat-stranger@example.test");
            Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync($"/api/v1/conversations/{id}/messages/{messageId}/file")).StatusCode);
            await AcademicCourseTests.Login(client,"student-b@example.test");
            Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync($"/api/v1/conversations/{id}/messages/{messageId}/file")).StatusCode);
        }
        finally
        {
            var absolute=Path.GetFullPath(root);
            if(Path.GetDirectoryName(absolute)!=Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())) || !Path.GetFileName(absolute).StartsWith("schoolgether-chat-test-",StringComparison.Ordinal))throw new InvalidOperationException("UnsafeTestCleanup");
            if(Directory.Exists(absolute))Directory.Delete(absolute,true);
        }
    }
    sealed class AttachmentFailure:SaveChangesInterceptor
    {
        public Guid Key;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,InterceptionResult<int> result,CancellationToken ct=default)
        {
            if(data.Context!.ChangeTracker.Entries<ConversationMessage>().Any(x=>x.Entity.ClientId==Key))throw new InvalidOperationException("Simulated save failure");
            return ValueTask.FromResult(result);
        }
    }
    sealed class AttachmentCommitFailure:DbTransactionInterceptor
    {
        public Guid Key;
        public override Task TransactionCommittedAsync(System.Data.Common.DbTransaction transaction,TransactionEndEventData data,CancellationToken ct=default)
        {
            if(data.Context!.ChangeTracker.Entries<ConversationMessage>().Any(x=>x.Entity.ClientId==Key))throw new InvalidOperationException("Simulated ambiguous commit");
            return Task.CompletedTask;
        }
    }
}


