using DocShare.Application.Abstractions;
using DocShare.Application.Common;
using DocShare.Application.DTO;
using DocShare.Application.Exceptions;
using DocShare.Core.Domain.Documents;
using FluentValidation;

namespace DocShare.Application.Documents;

/// <summary>Following a document while someone edits it. Nothing here is saved: the editor's browser saves through <see cref="DocumentService"/>.</summary>
public sealed class DocumentLiveService
{
    private readonly ILiveDocumentStore _live;
    private readonly IDocumentLivePublisher _publisher;
    private readonly DocumentReader _reader;
    private readonly DocumentService _documents;
    private readonly IDocumentHtmlConverter _html;
    private readonly IValidator<LiveChange> _changeValidator;
    private readonly ICurrentUser _currentUser;

    public DocumentLiveService(
        ILiveDocumentStore live,
        IDocumentLivePublisher publisher,
        DocumentReader reader,
        DocumentService documents,
        IDocumentHtmlConverter html,
        IValidator<LiveChange> changeValidator,
        ICurrentUser currentUser)
    {
        _live = live;
        _publisher = publisher;
        _reader = reader;
        _documents = documents;
        _html = html;
        _changeValidator = changeValidator;
        _currentUser = currentUser;
    }

    public async Task<LiveDocumentDto> Join(Guid documentId, string connectionId, CancellationToken cancellationToken = default)
    {
        await _reader.GetToView(documentId, cancellationToken);
        _live.Join(documentId, new LiveViewer(connectionId, _reader.UserId, _currentUser.FullName));
        await _publisher.AddToDocument(documentId, connectionId);

        DocumentDetailsDto document;
        try
        {
            // Checked again now that they are listed: had access been removed in between, RemoveUser would have missed them.
            document = _documents.ToDetails(await _reader.GetToView(documentId, cancellationToken));
        }
        catch
        {
            await Leave(documentId, connectionId);
            throw;
        }

        var state = _live.Get(documentId);
        document.Title = state.UnsavedTitle ?? document.Title;
        document.Content = state.UnsavedContent ?? document.Content;
        await PublishViewers(documentId);
        return new LiveDocumentDto
        {
            ConnectionId = connectionId,
            Document = document,
            Editor = state.Editor,
            Viewers = state.Viewers,
            Sequence = state.Sequence
        };
    }

    public async Task Leave(Guid documentId, string connectionId)
    {
        if (_live.Leave(documentId, connectionId) is { } departure)
            await PublishDepartures([departure]);
    }

    /// <summary>The browser closed or lost its connection.</summary>
    public Task Disconnect(string connectionId) => PublishDepartures(_live.LeaveAll(connectionId));

    /// <summary>Makes the caller the one editor, unless someone else is editing or the caller's copy is outdated.</summary>
    public async Task<StartEditingResultDto> StartEditing(
        Guid documentId, string connectionId, int version, CancellationToken cancellationToken = default)
    {
        var document = await _reader.GetToEdit(documentId, cancellationToken, track: false);
        var started = document.Version == version && _live.TryStartEditing(documentId, connectionId);
        if (started)
        {
            try
            {
                // Checked again now that they are the editor: had they been made a viewer in between, ChangeAccess would have missed them.
                await _reader.GetToEdit(documentId, cancellationToken, track: false);
            }
            catch
            {
                await StopEditing(documentId, connectionId);
                throw;
            }

            await PublishEditor(documentId);
        }

        return new StartEditingResultDto { Started = started, Editor = _live.Get(documentId).Editor, Version = document.Version };
    }

    public async Task Change(Guid documentId, string connectionId, LiveChange change)
    {
        var result = _changeValidator.Validate(change);
        if (!result.IsValid)
            throw new UserVisibleException(result.Errors[0].ErrorMessage);

        // Viewers put this straight on their screens, so it is cleaned just like a save.
        var state = _live.TryApplyChange(
            documentId, connectionId, change.Title ?? string.Empty, _html.Sanitize(change.Content ?? string.Empty))
            ?? throw new ConflictException("You are not editing this document any more.");
        await _publisher.ContentChanged(new ContentChangedDto
        {
            DocumentId = documentId,
            Title = state.UnsavedTitle!,
            Content = state.UnsavedContent!,
            Editor = state.Editor!,
            Sequence = state.Sequence
        });
    }

    public async Task StopEditing(Guid documentId, string connectionId)
    {
        if (_live.StopEditing(documentId, connectionId))
            await PublishEditor(documentId);
    }

    /// <summary>Call after the user's role changed. Someone who may no longer edit loses their turn, and what they hadn't saved.</summary>
    public async Task ChangeAccess(Guid documentId, Guid userId, DocumentAccess access)
    {
        var stopped = !access.CanEdit() && _live.StopEditingBy(documentId, userId);
        var connectionIds = _live.Get(documentId).Viewers
            .Where(viewer => viewer.UserId == userId)
            .Select(viewer => viewer.ConnectionId)
            .ToList();

        // Told about the role first, so their browser doesn't ask for the turn again when it hears that it ended.
        if (connectionIds.Count > 0)
            await _publisher.AccessChanged(new AccessChangedDto { DocumentId = documentId, Access = access }, connectionIds);
        if (stopped)
            await PublishEditor(documentId);
    }

    /// <summary>Call after the user's access was removed.</summary>
    public async Task RemoveUser(Guid documentId, Guid userId)
    {
        var departures = _live.RemoveUser(documentId, userId);
        if (departures.Count == 0)
            return;

        await PublishDepartures(departures);
        await _publisher.AccessRemoved(
            new AccessRemovedDto { DocumentId = documentId }, departures.Select(departure => departure.ConnectionId).ToList());
    }

    private async Task PublishDepartures(IReadOnlyList<LiveDeparture> departures)
    {
        // Everyone leaving stops receiving before anything is sent.
        foreach (var departure in departures)
            await _publisher.RemoveFromDocument(departure.DocumentId, departure.ConnectionId);

        foreach (var document in departures.GroupBy(departure => departure.DocumentId))
        {
            if (document.Any(departure => departure.WasEditing))
                await PublishEditor(document.Key);
            await PublishViewers(document.Key);
        }
    }

    private Task PublishEditor(Guid documentId)
    {
        var state = _live.Get(documentId);
        return _publisher.EditorChanged(new EditorChangedDto { DocumentId = documentId, Editor = state.Editor, Sequence = state.Sequence });
    }

    private Task PublishViewers(Guid documentId)
        => _publisher.ViewersChanged(new ViewersChangedDto { DocumentId = documentId, Viewers = _live.Get(documentId).Viewers });
}
