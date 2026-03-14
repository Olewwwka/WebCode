namespace ProjectService.Core.Enums
{
    public enum ProjectActions
    {
        CreatedProject = 1,
        UpdatedProject = 2,
        DeletedProject = 3,
        RestoredProject = 4,

        CreatedFile = 10,
        UpdatedFile = 11,
        DeletedFile = 12,
        RenamedFile = 13,
        MovedFile = 14,

        InvitedToProject = 20,
        AcceptedInvitation = 21,
        DeclinedInvitation = 22,
        AddedToProject = 23,
        RemovedFromProject = 24,
        ChangedParticipantRole = 25,

        CreatedCommit = 30,
        RevertedCommit = 31,

        JoinedProjectSession = 40,
        LeftProjectSession = 41,
        CursorMoved = 42,
        TextChanged = 43,

        CodeExecuted = 50,
        BuildStarted = 51,
        BuildSucceeded = 52,
        BuildFailed = 53,

        CommentAdded = 60,
        NotificationSent = 61
    }
}
