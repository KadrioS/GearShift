using System;
using GearShift.Core;

namespace GearShift;

internal sealed class RenameReceiver : TextReceiver
{
    private readonly SetStore _store;
    private readonly int _index;

    public RenameReceiver(SetStore store, int index)
    {
        _store = store;
        _index = index;
    }

    public string GetText()
    {
        if (_index >= 0 && _index < _store.Sets.Count)
        {
            return _store.Sets[_index].Name;
        }

        return string.Empty;
    }

    public void SetText(string text)
    {
        try
        {
            // The text box outlives a logout; never rename a set of another character's store.
            if (!PersistenceAdapter.IsLoaded || !ReferenceEquals(PersistenceAdapter.Store, _store))
            {
                return;
            }

            if (_store.Rename(_index, text ?? string.Empty))
            {
                PersistenceAdapter.Save();
                GearShiftWindow.MarkDirty();
            }
        }
        catch (Exception ex)
        {
            Log.Error("Rename failed: " + ex);
        }
    }
}
