using DungeonMarketplace.Core;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace
{
    public Task<Result<int>> RetrySyncConflictAsync(CommandContext context,Guid transactionId,CancellationToken cancellationToken=default)
        => ResultAsync(()=>_store.WriteAsync("AuthorizeSyncRetry",context.OperationId,_clock.UtcNow,async tx=>
        {
            var actor=await AuthorizeAsync(tx,context.SessionId,Role.Administrator);ValidateContext(context);Require(transactionId!=Guid.Empty);
            var hash=Hashing.Text(actor.UserId+"|"+Id(transactionId)+"|"+context.Reason);
            var replay=await OperationAsync(tx,"sync-retry:"+Id(context.OperationId),hash);
            if(replay is not null)return (await tx.QueryAsync<OutboxRow>("SELECT * FROM [OutboxRow] WHERE [TransactionId]=@p1",replay.ResultId)).Count;
            var original=await tx.QueryAsync<OutboxRow>("SELECT * FROM [OutboxRow] WHERE [TransactionId]=@p1",Id(transactionId));
            Require(original.Count>0 && original.All(row=>row.State==3),ResultCode.Conflict);
            foreach(var row in original)
                AccessTransaction.RequireAffected(await tx.ExecuteAsync("UPDATE [OutboxRow] SET [State]=0,[LeaseId]=@p1,[LeaseUntilUtc]=@p2,[NextAttemptUtc]=@p3 WHERE [EventId]=@p4 AND [State]=3","","","",row.EventId));
            foreach(var conflict in await tx.QueryAsync<ConflictRow>("SELECT * FROM [ConflictRow] WHERE [TransactionId]=@p1",Id(transactionId)))
            {conflict.Resolved=1;await tx.UpdateAsync(conflict,"ConflictId");}
            await RememberAsync(tx,"sync-retry:"+Id(context.OperationId),hash,Id(transactionId),"SyncRetry");
            tx.Reason=context.Reason;tx.Touch("audit",Id(Guid.NewGuid()),"SyncRetryAuthorized");return original.Count;
        },cancellationToken));
}
