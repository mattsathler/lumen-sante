namespace LumenSante
{
    public enum CharacterCreationStatus { Pending, Confirmed, Cancelled, Unavailable }

    // All calls occur on the SHVDN script thread. Restore may replace the player ped.
    public interface ICharacterProvider
    {
        bool Contains(string characterId);
        // True requires IsCurrent(id) to also return true before returning.
        bool Restore(string characterId);
        bool IsCurrent(string characterId);
        // Provider prepares any special interior required by this destination.
        CharacterLocation GetSafeLocation(string characterId);
        // Takes over the black screen and reveals its UI when ready.
        void BeginCreation();
        // Must expose cancellation; confirmation requires a persisted, existing profile ID.
        CharacterCreationStatus PollCreation(out string selectedCharacterId);
        void CloseCreation();
    }
}
