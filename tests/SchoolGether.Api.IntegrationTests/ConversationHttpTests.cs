using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SchoolGether.Application.Conversations;
using SchoolGether.Infrastructure.Persistence;
namespace SchoolGether.Api.IntegrationTests;
public sealed class ConversationHttpTests
{
    [Fact] public Task Conversation_access_search_and_replay_require_current_links() => VerifyAsync(null);
    [Fact] public Task Revocation_between_authorization_and_message_query_does_not_disclose_messages() => VerifyAsync(null,true);
    internal static async Task VerifyAsync(string? connection,bool interleave=false,bool parallel=false)
    {
        await using var seed = new IdentityFactory(mySqlConnectionString: connection); await seed.SeedAsync();
        Func<Task>? afterAuthorization=null;
        Func<ConversationScope,Task>? beforeCommit=null;
        Action<ConversationScope>? beforeFind=null;
        var commitBarrier=new ConversationCommitBarrier();
        await using var factory=seed.WithWebHostBuilder(builder=>builder.ConfigureServices(services=>
        {
            services.ConfigureDbContext<SchoolGetherDbContext>(options=>options.AddInterceptors(commitBarrier));
            var descriptor=services.Single(x=>x.ServiceType==typeof(IConversationStore));services.RemoveAll<IConversationStore>();
            services.AddScoped<IConversationStore>(sp=>new InterleavedConversationStore((IConversationStore)ActivatorUtilities.CreateInstance(sp,descriptor.ImplementationType!),async()=>{if(afterAuthorization is { } action){afterAuthorization=null;await action();}},s=>beforeCommit?.Invoke(s)??Task.CompletedTask,s=>beforeFind?.Invoke(s)));
        }));
        using var client = factory.CreateClient();
        var ids = await AcademicEnrolmentTests.Setup(seed,client); int teacher, unit;
        using (var scope = factory.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();teacher=await db.Users.Where(x=>x.Email=="teacher-a@example.test").Select(x=>x.Id).SingleAsync();unit=await db.ClassUnits.IgnoreQueryFilters().Where(x=>x.ClassId==ids.Class).Select(x=>x.UnitId).SingleAsync(); }
        var enrolment=await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course,ids.Class),new {ClientId=Guid.NewGuid(),StudentId=ids.Student}),HttpStatusCode.Created);
        var assignmentRoute=AcademicAssignmentTests.Route(ids.Course,ids.Class);
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(assignmentRoute,new {ClientId=Guid.NewGuid(),TeacherId=teacher,UnitId=unit}),HttpStatusCode.Created);
        var otherTeacher = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/identity/users",new {Email="chat-teacher@example.test",Password=IdentityFactory.Password,Name="Outro docente",Role="Teacher"}),HttpStatusCode.Created);
        using var independent=factory.CreateClient();int independentConversation=0;
        if(parallel)
        {
            await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/identity/users",new {Email="chat-independent@example.test",Password=IdentityFactory.Password,Name="Docente independente",Role="Teacher"}),HttpStatusCode.Created);
            var fourth=await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/identity/users",new {Email="chat-fourth@example.test",Password=IdentityFactory.Password,Name="Quarto docente",Role="Teacher"}),HttpStatusCode.Created);
            await AcademicCourseTests.Login(independent,"chat-independent@example.test");
            independentConversation=(await AcademicCourseTests.Read(await independent.PostAsJsonAsync("/api/v1/conversations",new {RecipientId=fourth.GetProperty("id").GetInt32(),ClientId=Guid.NewGuid()}))).GetProperty("id").GetInt32();
        }
        await AcademicCourseTests.Login(client,"teacher-a@example.test"); var teacherAuth=client.DefaultRequestHeaders.Authorization;
        var recipientPage=await AcademicCourseTests.Read(await client.GetAsync("/api/v1/conversations/recipients?page=1&pageSize=1"));
        Assert.Single(recipientPage.GetProperty("items").EnumerateArray()); Assert.Equal(parallel?4:2,recipientPage.GetProperty("total").GetInt32());
        Assert.Equal(1,(await AcademicCourseTests.Read(await client.GetAsync("/api/v1/conversations/recipients?search=student-a"))).GetProperty("total").GetInt32());
        var teacherPair = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/conversations",new {RecipientId=otherTeacher.GetProperty("id").GetInt32(),ClientId=Guid.NewGuid()})); Assert.True(teacherPair.GetProperty("id").GetInt32() > 0);
        // The newly created teacher has no assignment/class in common. Institution
        // permissions still allow the pair to persist, receive and reply privately.
        var teacherPairId = teacherPair.GetProperty("id").GetInt32();
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/conversations/{teacherPairId}/messages", new { ClientId = Guid.NewGuid(), Text = "Entre docentes" }));
        using (var colleague = factory.CreateClient())
        {
            await AcademicCourseTests.Login(colleague, "chat-teacher@example.test");
            var received = await AcademicCourseTests.Read(await colleague.GetAsync($"/api/v1/conversations/{teacherPairId}/messages"));
            Assert.Equal("Entre docentes", Assert.Single(received.EnumerateArray()).GetProperty("text").GetString());
            await AcademicCourseTests.Read(await colleague.PostAsJsonAsync($"/api/v1/conversations/{teacherPairId}/messages", new { ClientId = Guid.NewGuid(), Text = "Resposta docente" }));
        }
        var teacherHistory = await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/conversations/{teacherPairId}/messages"));
        Assert.Equal(new[] { "Entre docentes", "Resposta docente" }, teacherHistory.EnumerateArray().Select(x => x.GetProperty("text").GetString()));
        var open=new {RecipientId=ids.Student,ClientId=Guid.NewGuid()};var result=await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/conversations",open));var id=result.GetProperty("id").GetInt32();
        Assert.Equal(id,(await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/conversations",open))).GetProperty("id").GetInt32());
        // Every open key is bound, including an open of an already-existing pair.
        var existingPairKey=Guid.NewGuid();
        Assert.Equal(id,(await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/conversations",new {RecipientId=ids.Student,ClientId=existingPairKey}))).GetProperty("id").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict,(await client.PostAsJsonAsync("/api/v1/conversations",new {RecipientId=otherTeacher.GetProperty("id").GetInt32(),ClientId=existingPairKey})).StatusCode);
        var message=new {ClientId=Guid.NewGuid(),Text="Palavra reservada"};var sent=await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/conversations/{id}/messages",message));
        Assert.Equal(sent.GetProperty("id").GetInt32(),(await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/conversations/{id}/messages",message))).GetProperty("id").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict,(await client.PostAsJsonAsync($"/api/v1/conversations/{id}/messages",new {message.ClientId,Text="Outro texto"})).StatusCode);
        var previousMessageId=sent.GetProperty("id").GetInt32();
        if(parallel)
        {
            var entered=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var release=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            beforeCommit=async s=>{if(s.ActorId==teacher&&s.Operation=="send"){entered.TrySetResult();await release.Task;}};
            var held=client.PostAsJsonAsync($"/api/v1/conversations/{id}/messages",new {ClientId=Guid.NewGuid(),Text="Transação suspensa"});
            try
            {
                await entered.Task.WaitAsync(TimeSpan.FromSeconds(15));
                await AcademicCourseTests.Read(await independent.PostAsJsonAsync($"/api/v1/conversations/{independentConversation}/messages",new {ClientId=Guid.NewGuid(),Text="Par independente"}).WaitAsync(TimeSpan.FromSeconds(10)));
            }
            finally {beforeCommit=null;release.TrySetResult();previousMessageId=(await AcademicCourseTests.Read(await held)).GetProperty("id").GetInt32();}

            using var sameConversation=factory.CreateClient();await AcademicCourseTests.Login(sameConversation,"student-a@example.test");
            var secondReachedStore=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            beforeFind=s=>{if(s.ActorId==ids.Student&&s.Operation=="send")secondReachedStore.TrySetResult();};
            commitBarrier.FirstKey=Guid.NewGuid();
            var firstWrite=client.PostAsJsonAsync($"/api/v1/conversations/{id}/messages",new {ClientId=commitBarrier.FirstKey,Text="Ordem de commit primeira"});
            Task<HttpResponseMessage>? secondWrite=null;
            try
            {
                var allocatedId=await commitBarrier.Inserted.Task.WaitAsync(TimeSpan.FromSeconds(15));
                Assert.True(allocatedId>previousMessageId);
                secondWrite=sameConversation.PostAsJsonAsync($"/api/v1/conversations/{id}/messages",new {ClientId=Guid.NewGuid(),Text="Ordem de commit segunda"});
                await secondReachedStore.Task.WaitAsync(TimeSpan.FromSeconds(15));
                // The second request has reached the store. It must remain blocked
                // until the first allocated ID is committed, so a cursor cannot pass it.
                await Task.WhenAny(secondWrite,Task.Delay(1000));
                Assert.False(secondWrite.IsCompleted,"The later message committed while the earlier allocated ID was still uncommitted.");
                var during=await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/conversations/{id}/messages?afterId={previousMessageId}"));
                Assert.Empty(during.EnumerateArray());
            }
            finally
            {
                beforeFind=null;commitBarrier.Release.TrySetResult();
                var firstCommitted=(await AcademicCourseTests.Read(await firstWrite)).GetProperty("id").GetInt32();
                if(secondWrite is not null)
                {
                    var secondCommitted=(await AcademicCourseTests.Read(await secondWrite)).GetProperty("id").GetInt32();
                    Assert.True(firstCommitted<secondCommitted);
                    var after=await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/conversations/{id}/messages?afterId={previousMessageId}"));
                    Assert.Equal(new[]{firstCommitted,secondCommitted},after.EnumerateArray().Select(x=>x.GetProperty("id").GetInt32()));
                    previousMessageId=secondCommitted;
                }
            }
        }
        var second=await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/conversations/{id}/messages",new {ClientId=Guid.NewGuid(),Text="Segunda"}));
        var older=await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/conversations/{id}/messages?pageSize=1&beforeId={second.GetProperty("id").GetInt32()}"));Assert.Equal(previousMessageId,older[0].GetProperty("id").GetInt32());
        for(var n=0;n<65;n++) await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/conversations/{id}/messages",new {ClientId=Guid.NewGuid(),Text="Fila "+n}));
        var cursor=second.GetProperty("id").GetInt32(); var caughtUp=new List<int>();
        while(true) { var batch=await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/conversations/{id}/messages?pageSize=30&afterId={cursor}")); var idsInBatch=batch.EnumerateArray().Select(x=>x.GetProperty("id").GetInt32()).ToArray(); caughtUp.AddRange(idsInBatch); if(idsInBatch.Length<30)break;cursor=idsInBatch[^1]; }
        Assert.Equal(65,caughtUp.Count); Assert.Equal(65,caughtUp.Distinct().Count());
        Assert.Equal(2,(await AcademicCourseTests.Read(await client.GetAsync("/api/v1/conversations?page=1&pageSize=1"))).GetProperty("total").GetInt32());
        Assert.Equal(1,(await AcademicCourseTests.Read(await client.GetAsync("/api/v1/conversations?search=reservada&page=1&pageSize=1"))).GetProperty("total").GetInt32());
        await AcademicCourseTests.Login(client,"student-a@example.test"); var studentAuth=client.DefaultRequestHeaders.Authorization;
        Assert.Single((await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/conversations/{id}/messages?pageSize=1"))).EnumerateArray());
        await AcademicCourseTests.Login(client,"student-b@example.test");Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync($"/api/v1/conversations/{id}/messages")).StatusCode);
        await AcademicCourseTests.Login(client,"admin-a@example.test");Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync($"/api/v1/conversations/{id}/messages")).StatusCode);
        async Task Revoke()
        {
            using var admin=factory.CreateClient();await AcademicCourseTests.Login(admin,"admin-a@example.test");
            await AcademicCourseTests.Read(await admin.PostAsJsonAsync($"{AcademicEnrolmentTests.Route(ids.Course,ids.Class)}/{enrolment.GetProperty("id").GetInt32()}/cancel",new {RowVersion=1}));
        }
        if(interleave)
        {
            afterAuthorization=Revoke;client.DefaultRequestHeaders.Authorization=studentAuth;
            Assert.Empty((await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/conversations/{id}/messages"))).EnumerateArray());
        }
        else await Revoke();
        client.DefaultRequestHeaders.Authorization=studentAuth;Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync($"/api/v1/conversations/{id}/messages")).StatusCode);
        client.DefaultRequestHeaders.Authorization=teacherAuth;Assert.Equal(0,(await AcademicCourseTests.Read(await client.GetAsync("/api/v1/conversations?search=reservada"))).GetProperty("total").GetInt32());Assert.Equal(HttpStatusCode.NotFound,(await client.PostAsJsonAsync($"/api/v1/conversations/{id}/messages",new {ClientId=Guid.NewGuid(),Text="Nova"})).StatusCode);
        Assert.Equal(0,(await AcademicCourseTests.Read(await client.GetAsync("/api/v1/conversations/recipients?search=student-a"))).GetProperty("total").GetInt32());
        // Reconciliation exposes only the actor's operation result, never revoked text/history.
        var resolved=await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/conversations/operations/send/{message.ClientId}?recipientId={ids.Student}"));
        Assert.Equal("Confirmed",resolved.GetProperty("status").GetString());Assert.Single(resolved.EnumerateObject());
        Assert.Equal("Unknown",(await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/conversations/operations/send/{Guid.NewGuid()}?recipientId={ids.Student}"))).GetProperty("status").GetString());
        Assert.Equal("Confirmed",(await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/conversations/operations/open/{existingPairKey}?recipientId={ids.Student}"))).GetProperty("status").GetString());
    }
}
