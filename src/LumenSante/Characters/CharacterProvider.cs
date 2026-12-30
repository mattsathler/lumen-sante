using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Native;
using GTA.UI;
using LumenSante.Apps;
using LumenSante.Interface;
using LumenSante.Persistence;
using LumenSante.Runtime;

namespace LumenSante.Characters
{
    internal sealed class CharacterProvider : ICharacterProvider, ICharacterPreparation, IDisposable
    {
        private enum Page { Closed, List, Profile, Editor, Character, Wardrobe, Heritage, Features, Appearance, Clothing, Props, Delete, Discard }
        private readonly CharacterProfileStore store;
        private readonly DoctorWalletStore wallets;
        internal DoctorWalletStore EstateWallet => wallets;
        internal AcademicStore Academics { get; }
        private readonly CharacterMenu menu;
        private readonly Action<string> log;
        private CharacterEditorScene scene;
        private CharacterProfile draft, picked;
        private int[] hairOptions = Array.Empty<int>();
        private readonly Dictionary<string, int[]> pieceOptions = new Dictionary<string, int[]>();
        private int pieceOptionsPed;
        private Page page;
        private string activeId, pendingSelection, createdId;
        private string cachedPhoneWalletId;
        private WalletReadSnapshot cachedPhoneWalletSource;
        private PhoneWalletSnapshot cachedPhoneWallet;
        private CharacterCreationStatus result;
        private bool startupCreation, keyboard;
        private Action<int> numericPickerApply;
        private Func<int, bool> numericPickerAllowed;
        private int numericPickerMinimum, numericPickerMaximum;
        private string numericPickerLabel;
        private bool selectionRestoresCharacter = true;
        private int editTransition;
        private DateTime editTransitionStarted;
        private bool editResetClothing;
        internal Action<string> DoctorChanged { get; set; }
        private HealthSettings uniformSettings;
        private StaffUniform selectedUniform;
        private string uniformTitle;
        internal bool SelectionReturnsFromEditor { get; private set; }
        internal bool IsOpen => page != Page.Closed;
        internal bool IsEditing => scene != null || editTransition != 0;
        internal string ActiveId => activeId;
        internal string ActiveName => activeId == null ? null : store.Find(activeId)?.Name;
        internal DateTime? ActiveCreatedUtc => store.CreatedUtc(activeId);
        internal bool ContainsProfile(string id) => store.Find(id) != null;
        internal int? ActiveBalance => activeId != null && wallets.TryGet(activeId, out int balance) ? balance : (int?)null;
        internal bool TryAdjustTestBalance(int delta)
        {
            if (activeId == null || !IsCurrent(activeId)) return false;
            const string description = "Test adjustment";
            return delta > 0
                ? wallets.TryCredit(activeId, delta, description, "dev-settings", null)
                : delta < 0 && wallets.TryDebit(activeId, -delta, description, "dev-settings", null);
        }
        internal bool TryDebitUlsaEvent(string doctorId, string occurrenceId, int amount, string title)
        {
            if (doctorId == null || doctorId != activeId || !ContainsProfile(doctorId) ||
                string.IsNullOrWhiteSpace(occurrenceId) || amount <= 0) return false;
            return wallets.TryDebit(doctorId, amount, "ULSA evento: " + title, "ulsa-event",
                "ulsa-event:" + doctorId + ":" + occurrenceId + ":debit");
        }
        internal bool TryRefundUlsaEvent(string doctorId, string occurrenceId, int amount, string title)
        {
            if (doctorId == null || !ContainsProfile(doctorId) || string.IsNullOrWhiteSpace(occurrenceId) || amount <= 0) return false;
            return wallets.TryCredit(doctorId, amount, "ULSA reembolso: " + title, "ulsa-event-refund",
                "ulsa-event:" + doctorId + ":" + occurrenceId + ":refund");
        }
        internal bool TryDebitRide4u(string doctorId, int amount, string description, string commandId)
        {
            if (!ContainsProfile(doctorId) || amount <= 0 || string.IsNullOrWhiteSpace(commandId)) return false;
            return wallets.TryDebit(doctorId, amount, description, "ride4u", commandId);
        }
        internal bool PayDuty(string id, int amount, string command) =>
            id == activeId && wallets.TryCredit(id, amount, "Plantão Eclipse", "clinical", command);

        internal bool TryCreditRide4u(string doctorId, int amount, string description, string commandId)
        {
            if (!ContainsProfile(doctorId) || amount <= 0 || string.IsNullOrWhiteSpace(commandId)) return false;
            return wallets.TryCredit(doctorId, amount, description, "ride4u", commandId);
        }
        internal PhoneWalletSnapshot ActivePhoneWallet
        {
            get
            {
                if (activeId == null) return PhoneWalletSnapshot.Unavailable("Doctor wallet unavailable.");
                WalletReadSnapshot snapshot = wallets.ReadSnapshot(activeId);
                if (string.Equals(cachedPhoneWalletId, activeId, StringComparison.Ordinal) &&
                    ReferenceEquals(cachedPhoneWalletSource, snapshot)) return cachedPhoneWallet;
                if (!snapshot.Available)
                {
                    cachedPhoneWalletId = activeId;
                    cachedPhoneWalletSource = snapshot;
                    cachedPhoneWallet = PhoneWalletSnapshot.Unavailable(snapshot.Error);
                    return cachedPhoneWallet;
                }
                var entries = new List<PhoneWalletEntry>(snapshot.Entries.Count);
                foreach (var entry in snapshot.Entries)
                    entries.Add(new PhoneWalletEntry
                    {
                        Id = entry.Id,
                        Sequence = entry.Sequence,
                        TimestampUtc = entry.TimestampUtc,
                        Amount = entry.Amount,
                        Description = entry.Description
                    });
                cachedPhoneWalletId = activeId;
                cachedPhoneWalletSource = snapshot;
                cachedPhoneWallet = PhoneWalletSnapshot.Create(snapshot.Balance, entries);
                return cachedPhoneWallet;
            }
        }
        internal Func<string, bool> ForgetSession { get; set; }
        internal Func<bool> InResidence { get; set; }
        internal Func<string, bool> ForgetVehicle { get; set; }
        internal Func<string, bool> RestoreVehicle { get; set; }

        internal CharacterProvider(MenuHost host, string root)
        {
            log = message => { try { Directory.CreateDirectory(root); File.AppendAllText(Path.Combine(root, "characters.log"), DateTime.UtcNow.ToString("O") + " " + message + Environment.NewLine); } catch { } };
            NativeCharacterAppearance.ConfigureHairCatalog(Path.GetDirectoryName(root), log);
            store = new CharacterProfileStore(root, log);
            wallets = new DoctorWalletStore(root, log);
            Academics = new AcademicStore(root, log);
            menu = new CharacterMenu(host, "LUMEN ~b~MENU", creator: true);
        }
        public bool Contains(string id) => store.Find(id) != null;
        public bool PrepareForRestore(string id)
        {
            var profile = store.Find(id);
            return profile != null && NativeCharacterAppearance.Prepare(profile.Appearance.Female);
        }
        public bool Restore(string id)
        {
            var profile = store.Find(id);
            if (profile == null || !NativeCharacterAppearance.Prepare(profile.Appearance.Female)) return false;
            var player = Game.Player.Character;
            uint requestedModel = NativeCharacterAppearance.Model(profile.Appearance.Female);
            bool modelAlreadyActive = player != null && player.Exists() &&
                unchecked((uint)player.Model.Hash) == requestedModel;
            if (!modelAlreadyActive)
            {
                log("Character restore: switching player model for " + id + ".");
                Function.Call(Hash.SET_PLAYER_MODEL, Game.Player.Handle, requestedModel);
                player = Game.Player.Character;
            }
            else log("Character restore: reusing current player model for " + id + ".");
            if (player == null || !player.Exists()) return false;
            log("Character restore: applying appearance for " + id + ".");
            NativeCharacterAppearance.DefaultClothing(player.Handle, CharacterAppearance.Create(profile.Appearance.Female));
            NativeCharacterAppearance.Apply(player.Handle, profile.Appearance);
            Function.Call(Hash.SET_MODEL_AS_NO_LONGER_NEEDED, requestedModel);
            if (!wallets.Ensure(id)) log("Wallet unavailable for " + id + ": " + wallets.Error);
            activeId = id;
            DoctorChanged?.Invoke(id);
            log("Character restore: completed for " + id + ".");
            return true;
        }
        public bool IsCurrent(string id)
        {
            var profile = store.Find(id);
            var player = Game.Player.Character;
            return id == activeId && profile != null && player != null && player.Exists() &&
                unchecked((uint)player.Model.Hash) == NativeCharacterAppearance.Model(profile.Appearance.Female);
        }
        public CharacterLocation GetSafeLocation(string id) => store.Find(id)?.Spawn?.Copy();
        public void BeginCreation()
        {
            startupCreation = true;
            result = CharacterCreationStatus.Pending;
            createdId = null;
            if (store.All().Length == 0) Edit(CharacterProfile.Create(NativeCharacterAppearance.Capture()), true);
            else
            {
                Navigate(Page.List);
                Function.Call(Hash.DO_SCREEN_FADE_IN, 500);
            }
        }
        public CharacterCreationStatus PollCreation(out string id) { id = createdId; return result; }
        public void CloseCreation() => Close();
        internal string TakeSelectionRequest(out bool returnsFromEditor, out bool restoreCharacter)
        {
            var id = pendingSelection;
            returnsFromEditor = SelectionReturnsFromEditor;
            restoreCharacter = selectionRestoresCharacter;
            pendingSelection = null;
            return id;
        }
        internal void OpenManager()
        {
            if (IsOpen) return;
            startupCreation = false;
            Navigate(Page.List);
        }
        private readonly Dictionary<Page, int> positions = new Dictionary<Page, int>();

        private void Navigate(Page next, bool returning = false)
        {
            if (IsOpen) positions[page] = menu.SelectedIndex;
            page = next;
            menu.Reset(returning && positions.TryGetValue(next, out int index) ? index : 0);
            if (next == Page.Appearance) PrepareHairOptions();
            scene?.FocusFace(next == Page.Heritage || next == Page.Features || next == Page.Appearance);
        }

        private void PrepareHairOptions()
        {
            hairOptions = scene == null ? Array.Empty<int>() : NativeCharacterAppearance.GetValidHairDrawables(
                scene.PedHandle, draft.Appearance.Female, log);
            int reportedCount = scene == null ? 0 : Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, scene.PedHandle, 2);
            log("Hair drawable filter: " + hairOptions.Length + " candidate(s) out of " + reportedCount + " reported drawable(s).");
            if (hairOptions.Length == 0)
            {
                log("Hair drawable filter found no valid hair candidates for preview ped " + (scene?.PedHandle ?? 0) + ".");
                return;
            }

            if (Array.IndexOf(hairOptions, draft.Appearance.Hair) >= 0) return;
            int previous = draft.Appearance.Hair;
            draft.Appearance.Hair = hairOptions[0];
            scene?.Changed();
            log("Hair drawable filter replaced unavailable drawable " + previous + " with " + draft.Appearance.Hair + ".");
        }

        private int[] PieceOptions(string key, Func<int[]> read)
        {
            if (scene == null) return Array.Empty<int>();
            if (pieceOptionsPed != scene.PedHandle)
            {
                pieceOptions.Clear();
                pieceOptionsPed = scene.PedHandle;
            }
            if (!pieceOptions.TryGetValue(key, out int[] values))
            {
                values = read() ?? Array.Empty<int>();
                pieceOptions.Add(key, values);
            }
            return values;
        }

        private void BeginIntegerInput(string label, int current, int minimum, int maximum,
            Action<int> apply, Func<int, bool> allowed = null)
        {
            if (apply == null || minimum > maximum)
            {
                Notification.PostTicker("Lumen Santé: no IDs available for " + label + ".", false, false);
                return;
            }
            numericPickerApply = apply;
            numericPickerAllowed = allowed;
            numericPickerMinimum = minimum;
            numericPickerMaximum = maximum;
            numericPickerLabel = label;
            Notification.PostTicker("Enter ID for " + label + " (" + minimum + " to " + maximum + ").", false, false);
            Function.Call(Hash.DISPLAY_ONSCREEN_KEYBOARD, 1, "FMMC_KEY_TIP8", "",
                current.ToString(System.Globalization.CultureInfo.InvariantCulture), "", "", "", 10);
            keyboard = true;
        }

        private static int Minimum(int[] values)
        {
            if (values == null || values.Length == 0) return 0;
            int minimum = values[0];
            for (int i = 1; i < values.Length; i++) if (values[i] < minimum) minimum = values[i];
            return minimum;
        }

        private static int Maximum(int[] values)
        {
            if (values == null || values.Length == 0) return -1;
            int maximum = values[0];
            for (int i = 1; i < values.Length; i++) if (values[i] > maximum) maximum = values[i];
            return maximum;
        }

        private static string FieldIcon(string label)
        {
            if (label.StartsWith("Texture · ")) return "texture";
            if (label.StartsWith("Opacity · ")) return "tune";
            if (label.StartsWith("Color · ") || label == "Hair color" || label == "Highlights") return "palette";
            switch (label)
            {
                case "Father": case "Mother": return "person";
                case "Resemblance": return "supervisor_account";
                case "Skin tone": case "Complexion": return "palette";
                case "Eye color": case "Eye opening": case "Glasses": return "visibility";
                case "Makeup": case "Blush": case "Lipstick": return "brush";
                case "Beard": case "Chest hair": case "Eyebrows": return "content_cut";
                case "Watch": case "Bracelet": return "watch";
                case "Earrings": return "hearing";
                case "Bag": return "work";
                case "Shoes": return "directions_walk";
                case "Decal": return "style";
                case "Hat": case "Mask": case "Arms / gloves": case "Pants": case "Accessory":
                case "Shirt": case "Vest": case "Jacket": return "checkroom";
                default: return "face";
            }
        }

        private CharacterMenu.Row PiecePicker(string label, int current, int[] options, Action<int> apply)
        {
            options = options ?? Array.Empty<int>();
            var row = new CharacterMenu.Row
            {
                Icon = FieldIcon(label), Label = label,
                Value = options.Length == 0 ? "Unavailable" :
                    !PickerValueRules.Contains(options, current) ? "Invalid ID" : current < 0 ? "None" : current.ToString(),
                Options = options, NumericInput = options.Length > 0
            };
            if (options.Length == 0) return row;
            row.Adjust = step =>
            {
                int index = Array.IndexOf(options, current);
                int next = index < 0 ? options[0] : options[(index + step + options.Length) % options.Length];
                if (next != current) apply(next);
            };
            row.Select = () => BeginIntegerInput(label, current, Minimum(options), Maximum(options), apply,
                value => PickerValueRules.Contains(options, value));
            return row;
        }
        internal void OpenUniform(HealthSettings settings, StaffUniform uniform)
        {
            if (IsOpen || activeId == null || settings.Owner != activeId) return;
            startupCreation = false;
            uniformSettings = settings;
            selectedUniform = uniform;
            switch (uniform.Role)
            {
                case StaffRole.Receptionist: uniformTitle = "Receptionist"; break;
                case StaffRole.Nurse: uniformTitle = "Nurse"; break;
                case StaffRole.Doctor: uniformTitle = "Doctor"; break;
                case StaffRole.Surgeon: uniformTitle = "Surgeon"; break;
            }
            draft = new CharacterProfile { Id = activeId, Appearance = settings.Uniform(uniform) };
            try
            {
                scene = new CharacterEditorScene(log);
                scene.Open(draft.Appearance, false);
                Navigate(Page.Editor);
            }
            catch
            {
                Close();
                throw;
            }
        }

        private void CopyOppositeUniform()
        {
            int ped = scene.PedHandle;
            int ClothingTextures(int slot, int drawable)
            {
                if (drawable >= Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, ped, slot)) return 0;
                return Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped, slot, drawable);
            }
            int PropTextures(int slot, int drawable)
            {
                if (drawable >= Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS, ped, slot)) return 0;
                return Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, ped, slot, drawable);
            }

            var source = uniformSettings.Uniform(selectedUniform.Opposite);
            bool complete = draft.Appearance.CopyUniformFrom(source, ClothingTextures, PropTextures);
            scene.Changed();
            if (!complete)
                Notification.PostTicker("LSHP: incompatible items kept. Missing textures reset to zero.", false, false);
        }

        private void SaveUniform()
        {
            if (draft.Id != activeId || uniformSettings.Owner != activeId ||
                !uniformSettings.SaveUniform(selectedUniform, draft.Appearance))
            {
                Notification.PostTicker("LSHP: could not save uniform.", false, false);
                return;
            }
            Close();
            Notification.PostTicker("LSHP: uniform saved.", false, false);
        }

        private void Edit(CharacterProfile profile, bool resetClothing)
        {
            if (!store.Writable) throw new InvalidOperationException(store.Error);
            draft = store.Copy(profile);
            editResetClothing = resetClothing;
            if (!resetClothing && InResidence?.Invoke()==true)
            {
                // Never start a native sky switch from a streamed apartment.
                Function.Call(Hash.DO_SCREEN_FADE_OUT,250);
                editTransition=4;
                editTransitionStarted=DateTime.UtcNow;
            }
            else if (!resetClothing)
            {
                Function.Call(Hash.SWITCH_TO_MULTI_FIRSTPART, Game.Player.Character.Handle, 0, 1);
                editTransition = 1;
                editTransitionStarted = DateTime.UtcNow;
            }
            else
            {
                scene = new CharacterEditorScene(log);
                scene.Open(draft.Appearance, true);
                Navigate(Page.Editor);
            }
        }
        internal void Update()
        {
            if (!IsOpen) return;
            try
            {
                if (editTransition != 0 && (DateTime.UtcNow - editTransitionStarted).TotalSeconds > 25)
                    throw new TimeoutException("Editor transition timed out.");
                if (editTransition == 1 && Function.Call<bool>(Hash.IS_SWITCH_TO_MULTI_FIRSTPART_FINISHED))
                {
                    Function.Call(Hash.DO_SCREEN_FADE_OUT, 250);
                    editTransition = 2;
                }
                if (editTransition == 2 && Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT))
                {
                    Function.Call(Hash.STOP_PLAYER_SWITCH);
                    editTransition = 3;
                    return;
                }
                if (editTransition == 4 && Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT)) editTransition=3;
                if (editTransition == 3 && !Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
                {
                    scene = new CharacterEditorScene(log);
                    scene.Open(draft.Appearance, editResetClothing);
                    Navigate(Page.Editor);
                    editTransition = 0;
                    return;
                }
                if (editTransition != 0) return;
                if (Game.Player.Character == null || !Game.Player.Character.Exists() || Game.Player.Character.IsDead ||
                    Game.IsCutsceneActive || Game.IsMissionActive)
                { result = CharacterCreationStatus.Cancelled; Close(); return; }
                if (scene != null)
                {
                    scene.Update(); scene.Frame();
                    if (!scene.Ready)
                    {
                        if (CharacterMenu.Back) { result = CharacterCreationStatus.Cancelled; Close(); }
                        return;
                    }
                }
                if (keyboard)
                {
                    int status = Function.Call<int>(Hash.UPDATE_ONSCREEN_KEYBOARD);
                    if (status == 0) return;
                    keyboard = false;
                    if (status == 1)
                    {
                        string name = Function.Call<string>(Hash.GET_ONSCREEN_KEYBOARD_RESULT);
                        if (numericPickerApply != null)
                        {
                            if (PickerValueRules.TryParse(name, numericPickerMinimum, numericPickerMaximum,
                                numericPickerAllowed, out int value)) numericPickerApply(value);
                            else Notification.PostTicker("Lumen Santé: invalid ID for " + numericPickerLabel + ".", false, false);
                        }
                        else if (!string.IsNullOrWhiteSpace(name)) draft.Name = name.Trim().Replace("~", "");
                    }
                    numericPickerApply = null;
                    numericPickerAllowed = null;
                    numericPickerLabel = null;
                    return;
                }
                menu.HandleInput(Back);
                if (IsOpen && !keyboard && editTransition == 0 && (scene == null || scene.Ready))
                    menu.Show(Title(), Rows());
            }
            catch (Exception error)
            {
                log(error.ToString());
                result = CharacterCreationStatus.Unavailable;
                try { Close(); } catch (Exception cleanup) { log(cleanup.ToString()); }
                Notification.PostTicker("Lumen Santé: editor interrupted. Check characters.log.", false, false);
            }
        }

        private string Title()
        {
            switch (page)
            {
                case Page.List: return "Your doctors";
                case Page.Profile: return picked?.Name ?? "Doctor";
                case Page.Editor: return uniformTitle ?? "Main menu";
                case Page.Delete: return "Confirm deletion";
                case Page.Discard: return "Discard changes?";
                case Page.Features: return "Facial features";
                case Page.Appearance: return "Hair, eyes and skin";
                case Page.Props: return "Accessories";
                default: return page.ToString();
            }
        }

        private List<CharacterMenu.Row> Rows()
        {
            var rows = new List<CharacterMenu.Row>();
            void Action(string name, string icon, System.Action action, string description = null, MenuTone tone = MenuTone.Normal) => rows.Add(new CharacterMenu.Row
            {
                Label = name, Select = action, Description = description,
                Icon = icon, Tone = tone
            });
            void Int(string name, int value, int minimum, int maximum, Action<int> set) => rows.Add(new CharacterMenu.Row
            {
                Icon = FieldIcon(name), Label = name, Value = value < 0 ? "None" : value.ToString(),
                NumericInput = true,
                Slider = name.IndexOf("color", StringComparison.OrdinalIgnoreCase) >= 0 || name == "Highlights", Number = value, Minimum = minimum, Maximum = maximum,
                Adjust = step => { set(Math.Max(minimum, Math.Min(maximum, value + step))); scene?.Changed(heritageChanged: page == Page.Heritage); },
                Select = () => BeginIntegerInput(name, value, minimum, Math.Max(minimum, maximum),
                    next => { set(next); scene?.Changed(heritageChanged: page == Page.Heritage); })
            });
            void Float(string name, float value, float minimum, float maximum, Action<float> set) => rows.Add(new CharacterMenu.Row
            {
                Icon = FieldIcon(name), Label = name, Value = value.ToString("0.00"),
                Slider = true, Number = value, Minimum = minimum, Maximum = maximum,
                Adjust = step => { set((float)Math.Round(Math.Max(minimum, Math.Min(maximum, value + step * .05f)), 2)); scene?.Changed(heritageChanged: page == Page.Heritage); }
            });
            if (page == Page.List)
            {
                Action("Create doctor", "person_add", () => Edit(CharacterProfile.Create(NativeCharacterAppearance.Capture()), true), tone: MenuTone.Positive);
                foreach (var profile in store.All())
                {
                    var item = profile;
                    bool active = item.Id == activeId;
                    Action(item.Name + (active ? " · Active" : ""), active ? "verified_user" : "person",
                        () => { picked = item; Navigate(Page.Profile); });
                }
                Action("Close", "close", () => { result = CharacterCreationStatus.Cancelled; Close(); });
            }
            else if (page == Page.Profile)
            {
                Action("Play as this doctor", "play_arrow", () =>
                {
                    if (startupCreation) { createdId = picked.Id; result = CharacterCreationStatus.Confirmed; }
                    else { SelectionReturnsFromEditor = false; selectionRestoresCharacter = true; pendingSelection = picked.Id; Close(); }
                }, tone: MenuTone.Positive);
                Action("Edit character", "edit", () => Edit(picked, false));
                Action("Delete doctor", "delete", () => Navigate(Page.Delete), tone: MenuTone.Destructive);
                Action("Back", "arrow_back", Back);
            }
            else if (page == Page.Delete)
            {
                Action("Cancel", "close", Back);
                Action("Confirm deletion", "delete", () =>
                {
                    // Clear selection first. If profile deletion fails it remains selectable in the list.
                    if (ForgetSession != null && !ForgetSession(picked.Id)) throw new IOException("Could not clear the doctor session.");
                    if (ForgetVehicle != null && !ForgetVehicle(picked.Id)) throw new IOException("Could not remove the doctor's vehicle.");
                    if (!store.Delete(picked.Id))
                    {
                        if (RestoreVehicle != null && !RestoreVehicle(picked.Id))
                            log("Vehicle retirement rollback failed after doctor deletion refusal for " + picked.Id + ".");
                        throw new IOException(store.Error ?? "Could not delete this doctor.");
                    }
                    Academics.Delete(picked.Id);
                    if (!wallets.Delete(picked.Id)) log("Wallet cleanup unavailable for " + picked.Id + ": " + wallets.Error);
                    if (activeId == picked.Id)
                    {
                        activeId = null;
                        DoctorChanged?.Invoke(null);
                    }
                    Navigate(Page.List);
                }, tone: MenuTone.Destructive);
            }
            else if (page == Page.Discard)
            {
                Action("Continue editing", "edit", Back);
                Action("Discard changes", "delete", Discard, tone: MenuTone.Destructive);
            }
            else if (page == Page.Editor && uniformSettings != null)
            {
                Action("Clothing", "checkroom", () => Navigate(Page.Clothing));
                Action("Accessories", "watch", () => Navigate(Page.Props));
                Action("Copy from opposite sex", "people", CopyOppositeUniform);
                Action("Restore defaults", "history", () =>
                {
                    draft.Appearance = uniformSettings.Preset(selectedUniform);
                    scene.ResetUniform(draft.Appearance);
                }, tone: MenuTone.Destructive);
                Action("Save uniform", "check_circle", SaveUniform, tone: MenuTone.Positive);
                Action("Cancel", "close", () => Navigate(Page.Discard));
            }
            else if (page == Page.Editor)
            {
                Action("Character", "person", () => Navigate(Page.Character), "Change your name, model and appearance.");
                Action("Wardrobe", "checkroom", () => Navigate(Page.Wardrobe), "Choose clothing and accessories.");
                Action("Save character", "check_circle", Save, "Save this doctor and return to the game.", tone: MenuTone.Positive);
                Action("Cancel", "close", () => Navigate(Page.Discard), "Review your changes before leaving.");
            }
            else if (page == Page.Wardrobe)
            {
                Action("Clothing", "checkroom", () => Navigate(Page.Clothing), "Choose garments and textures.");
                Action("Accessories", "watch", () => Navigate(Page.Props), "Choose hats, glasses, watches and more.");
            }
            else if (page == Page.Character)
            {
                Action("Name: " + draft.Name, "edit", () =>
                {
                    Function.Call(Hash.DISPLAY_ONSCREEN_KEYBOARD, 1, "FMMC_KEY_TIP8", "", draft.Name, "", "", "", 32);
                    keyboard = true;
                });
                rows.Add(new CharacterMenu.Row { Icon = "accessibility", Label = "Model", Choices = new[] { "Female", "Male" }, Value = draft.Appearance.Female ? "Female" : "Male",
                    Adjust = step => { draft.Appearance.Female = !draft.Appearance.Female; scene.Changed(true); } });
                Action("Heritage", "supervisor_account", () => Navigate(Page.Heritage), "Choose parents, resemblance and skin tone.");
                Action("Facial features", "face", () => Navigate(Page.Features), "Adjust individual facial features.");
                Action("Hair, eyes and skin", "content_cut", () => Navigate(Page.Appearance), "Choose hair, makeup and skin details.");
            }
            else
            {
                var a = draft.Appearance;
                int ped = scene.PedHandle;
                if (page == Page.Heritage)
                {
                    Int("Father", a.Father, 0, 45, value => a.Father = value);
                    Int("Mother", a.Mother, 0, 45, value => a.Mother = value);
                    Float("Resemblance", a.ShapeMix, 0, 1, value => a.ShapeMix = value);
                    Float("Skin tone", a.SkinMix, 0, 1, value => a.SkinMix = value);
                }
                else if (page == Page.Features)
                {
                    string[] labels = { "Nose width", "Nose height", "Nose length", "Nose profile", "Nose tip", "Nose shift", "Brow height", "Brow depth", "Cheekbone height", "Cheekbone width", "Cheeks", "Eye opening", "Lips", "Jaw width", "Jaw shape", "Chin height", "Chin depth", "Chin cleft", "Chin shape", "Neck" };
                    for (int i = 0; i < labels.Length; i++) { int slot = i; Float(labels[i], a.Features[i], -1, 1, value => a.Features[slot] = value); }
                }
                else if (page == Page.Appearance)
                {
                    rows.Add(new CharacterMenu.Row
                    {
                        Icon = "content_cut", Label = "Hair",
                        Value = hairOptions.Length == 0 ? "None available" : a.Hair.ToString(),
                        Options = hairOptions, NumericInput = hairOptions.Length > 0,
                        Select = hairOptions.Length == 0 ? null : () => BeginIntegerInput("Hair", a.Hair,
                            Minimum(hairOptions), Maximum(hairOptions), value => { a.Hair = value; scene?.Changed(); },
                            value => PickerValueRules.Contains(hairOptions, value)),
                        Adjust = hairOptions.Length < 2 ? null : step =>
                        {
                            int index = Array.IndexOf(hairOptions, a.Hair);
                            if (index < 0) index = 0;
                            index = (index + step % hairOptions.Length + hairOptions.Length) % hairOptions.Length;
                            a.Hair = hairOptions[index];
                            scene?.Changed();
                        }
                    });
                    int colors = Function.Call<int>(Hash.GET_NUM_PED_HAIR_TINTS) - 1;
                    Int("Hair color", a.HairColor, 0, colors, value => a.HairColor = value);
                    Int("Highlights", a.HairHighlight, 0, colors, value => a.HairHighlight = value);
                    Int("Eye color", a.EyeColor, 0, 31, value => a.EyeColor = value);
                    string[] labels = { "Blemishes", "Beard", "Eyebrows", "Age", "Makeup", "Blush", "Complexion", "Sun damage", "Lipstick", "Moles", "Chest hair", "Body blemishes", "Extra blemishes" };
                    for (int i = 0; i < 13; i++)
                    {
                        int slot = i;
                        Int(labels[i], a.Overlays[i], -1, Function.Call<int>(Hash.GET_PED_HEAD_OVERLAY_NUM, i) - 1, value => a.Overlays[slot] = value);
                        Float("Opacity · " + labels[i], a.Opacity[i], 0, 1, value => a.Opacity[slot] = value);
                        bool hairPalette = i == 1 || i == 2 || i == 4 || i == 10;
                        if (hairPalette || i == 5 || i == 8)
                            Int("Color · " + labels[i], a.OverlayColors[i], 0,
                                Math.Max(0, Function.Call<int>(hairPalette ? Hash.GET_NUM_PED_HAIR_TINTS : Hash.GET_NUM_PED_MAKEUP_TINTS) - 1),
                                value => a.OverlayColors[slot] = value);
                    }
                }
                else if (page == Page.Clothing)
                {
                    string[] labels = { "", "Mask", "", "Arms / gloves", "Pants", "Bag", "Shoes", "Accessory", "Shirt", "Vest", "Decal", "Jacket" };
                    for (int i = 1; i < 12; i++)
                    {
                        if (i == 2) continue; int slot = i;
                        int[] drawables = PieceOptions("clothing:" + slot,
                            () => NativeCharacterAppearance.GetValidClothingDrawables(ped, slot));
                        rows.Add(PiecePicker(labels[i], a.Clothing[i], drawables, value =>
                        {
                            int[] textures = PieceOptions("clothing-texture:" + slot + ":" + value,
                                () => NativeCharacterAppearance.GetValidClothingTextures(ped, slot, value));
                            a.Clothing[slot] = value;
                            a.Textures[slot] = PickerValueRules.Contains(textures, a.Textures[slot])
                                ? a.Textures[slot] : textures.Length == 0 ? 0 : textures[0];
                            a.Palettes[slot] = 0;
                            scene?.Changed();
                        }));
                        int[] textureOptions = a.Clothing[slot] < 0 ? Array.Empty<int>() : PieceOptions(
                            "clothing-texture:" + slot + ":" + a.Clothing[slot],
                            () => NativeCharacterAppearance.GetValidClothingTextures(ped, slot, a.Clothing[slot]));
                        rows.Add(PiecePicker("Texture · " + labels[i], a.Textures[i], textureOptions, value =>
                        { a.Textures[slot] = value; scene?.Changed(); }));
                    }
                }
                else if (page == Page.Props)
                {
                    int[] slots = { 0, 1, 2, 6, 7 }; string[] labels = { "Hat", "Glasses", "Earrings", "Watch", "Bracelet" };
                    for (int i = 0; i < slots.Length; i++)
                    {
                        int slot = slots[i];
                        int[] drawables = PieceOptions("prop:" + slot,
                            () => NativeCharacterAppearance.GetValidPropDrawables(ped, slot));
                        rows.Add(PiecePicker(labels[i], a.Props[slot], drawables, value =>
                        {
                            int[] textures = value < 0 ? Array.Empty<int>() : PieceOptions("prop-texture:" + slot + ":" + value,
                                () => NativeCharacterAppearance.GetValidPropTextures(ped, slot, value));
                            a.Props[slot] = value;
                            a.PropTextures[slot] = PickerValueRules.Contains(textures, a.PropTextures[slot])
                                ? a.PropTextures[slot] : textures.Length == 0 ? 0 : textures[0];
                            scene?.Changed();
                        }));
                        if (a.Props[slot] >= 0)
                        {
                            int drawable = a.Props[slot];
                            int[] textureOptions = PieceOptions("prop-texture:" + slot + ":" + drawable,
                                () => NativeCharacterAppearance.GetValidPropTextures(ped, slot, drawable));
                            rows.Add(PiecePicker("Texture · " + labels[i], a.PropTextures[slot], textureOptions,
                                value => { a.PropTextures[slot] = value; scene?.Changed(); }));
                        }
                    }
                }
                Action("Back", "arrow_back", Back);
            }
            return rows;
        }
        private void Back()
        {
            if (page == Page.List) { result = CharacterCreationStatus.Cancelled; Close(); }
            else if (page == Page.Profile) Navigate(Page.List, returning: true);
            else if (page == Page.Delete) Navigate(Page.Profile, returning: true);
            else if (page == Page.Heritage || page == Page.Features || page == Page.Appearance) Navigate(Page.Character, returning: true);
            else if (page == Page.Clothing || page == Page.Props) Navigate(uniformSettings == null ? Page.Wardrobe : Page.Editor, returning: true);
            else if (page == Page.Editor) Navigate(Page.Discard);
            else Navigate(Page.Editor, returning: true);
        }
        private void Save()
        {
            if (!store.Save(draft)) { Notification.PostTicker("Lumen Santé: " + store.Error, false, false); return; }
            if (!wallets.Ensure(draft.Id)) log("Wallet unavailable for " + draft.Id + ": " + wallets.Error);
            createdId = draft.Id;
            result = CharacterCreationStatus.Confirmed;
            if (!startupCreation) { SelectionReturnsFromEditor = true; selectionRestoresCharacter = true; pendingSelection = draft.Id; Close(); }
        }
        private void Discard()
        {
            result = CharacterCreationStatus.Cancelled;
            if (!startupCreation && uniformSettings == null)
            {
                SelectionReturnsFromEditor = true;
                selectionRestoresCharacter = false;
                pendingSelection = activeId ?? string.Empty;
            }
            Close();
        }
        private void Close()
        {
            try
            {
                if (keyboard) Function.Call(Hash.CANCEL_ONSCREEN_KEYBOARD);
                if (editTransition != 0)
                {
                    if (editTransition==1 || editTransition==2) Function.Call(Hash.STOP_PLAYER_SWITCH);
                    Function.Call(Hash.DO_SCREEN_FADE_IN, 0);
                    editTransition = 0;
                }
                scene?.Dispose();
            }
            finally
            {
                keyboard = false;
                numericPickerApply = null;
                numericPickerAllowed = null;
                numericPickerLabel = null;
                scene = null;
                pieceOptions.Clear();
                pieceOptionsPed = 0;
                positions.Clear();
                page = Page.Closed;
                menu.Release();
                draft = null;
                uniformSettings = null;
                uniformTitle = null;
            }
        }
        public void Dispose() => Close();
    }
}

