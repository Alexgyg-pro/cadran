namespace Cadran.Services;

public class UndoableAction
{
    public required Action Undo { get; init; }
    public required Action Redo { get; init; }
}

/// <summary>
/// Pile d'annulation/rétablissement limitée aux reclassements (changement de quadrant).
/// En mémoire uniquement, vidée à la fermeture de l'application.
/// </summary>
public class UndoManager
{
    private readonly Stack<UndoableAction> _undoStack = new();
    private readonly Stack<UndoableAction> _redoStack = new();

    public bool PeutAnnuler => _undoStack.Count > 0;
    public bool PeutRetablir => _redoStack.Count > 0;

    public void Enregistrer(UndoableAction action)
    {
        _undoStack.Push(action);
        _redoStack.Clear();
    }

    public void Annuler()
    {
        if (_undoStack.Count == 0)
        {
            return;
        }

        var action = _undoStack.Pop();
        action.Undo();
        _redoStack.Push(action);
    }

    public void Retablir()
    {
        if (_redoStack.Count == 0)
        {
            return;
        }

        var action = _redoStack.Pop();
        action.Redo();
        _undoStack.Push(action);
    }
}
