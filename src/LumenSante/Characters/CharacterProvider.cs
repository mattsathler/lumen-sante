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
        private enum Page { Closed, List, Profile, Editor, Heritage, Features, Appearance, Clothing, Props, Delete, Discard }
        private readonly CharacterProfileStore store;
        private readonly DoctorWalletStore wallets;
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
            const string description = "Ajuste de teste";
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
                if (activeId == null) return PhoneWalletSnapshot.Unavailable("Carteira do médico indisponível.");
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
        internal Func<string, bool> ForgetVehicle { get; set; }
        internal Func<string, bool> RestoreVehicle { get; set; }

        internal CharacterProvider(string root)
        {
            log = message => { try { Directory.CreateDirectory(root); File.AppendAllText(Path.Combine(root, "characters.log"), DateTime.UtcNow.ToString("O") + " " + message + Environment.NewLine); } catch { } };
            NativeCharacterAppearance.ConfigureHairCatalog(Path.GetDirectoryName(root), log);
            store = new CharacterProfileStore(root, log);
            wallets = new DoctorWalletStore(root, log);
            Academics = new AcademicStore(root, log);
            menu = new CharacterMenu(root, log);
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
        private void Navigate(Page next)
        {
            page = next; menu.Reset();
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
                Notification.PostTicker("Lumen Santé: não há IDs disponíveis para " + label + ".", false, false);
                return;
            }
            numericPickerApply = apply;
            numericPickerAllowed = allowed;
            numericPickerMinimum = minimum;
            numericPickerMaximum = maximum;
            numericPickerLabel = label;
            Notification.PostTicker("Digite o ID de " + label + " (" + minimum + " a " + maximum + ").", false, false);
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

        private CharacterMenu.Row PiecePicker(string label, int current, int[] options, Action<int> apply)
        {
            options = options ?? Array.Empty<int>();
            var row = new CharacterMenu.Row
            {
                Label = label,
                Value = options.Length == 0 ? "Indisponível" :
                    !PickerValueRules.Contains(options, current) ? "ID inválido" : current < 0 ? "Nenhum" : current.ToString(),
                Icon = CharacterMenuIcons.Subject(label),
                NumericInput = options.Length > 0
            };
            if (options.Length == 0) return row;
            row.Adjust = step =>
            {
                int next = PickerValueRules.Step(options, current, step);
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
                case StaffRole.Receptionist: uniformTitle = "Recepcionista"; break;
                case StaffRole.Nurse: uniformTitle = uniform.Female ? "Enfermeira" : "Enfermeiro"; break;
                case StaffRole.Doctor: uniformTitle = uniform.Female ? "Médica" : "Médico"; break;
                case StaffRole.Surgeon: uniformTitle = uniform.Female ? "Cirurgiã" : "Cirurgião"; break;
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
                Notification.PostTicker("LSHP: peças incompatíveis foram mantidas e texturas indisponíveis voltaram a zero.", false, false);
        }

        private void SaveUniform()
        {
            if (draft.Id != activeId || uniformSettings.Owner != activeId ||
                !uniformSettings.SaveUniform(selectedUniform, draft.Appearance))
            {
                Notification.PostTicker("LSHP: não foi possível salvar o uniforme.", false, false);
                return;
            }
            Close();
            Notification.PostTicker("LSHP: uniforme salvo.", false, false);
        }

        private void Edit(CharacterProfile profile, bool resetClothing)
        {
            if (!store.Writable) throw new InvalidOperationException(store.Error);
            draft = store.Copy(profile);
            editResetClothing = resetClothing;
            if (!resetClothing)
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
                            else Notification.PostTicker("Lumen Santé: ID inválido para " + numericPickerLabel + ".", false, false);
                        }
                        else if (!string.IsNullOrWhiteSpace(name)) draft.Name = name.Trim().Replace("~", "");
                    }
                    numericPickerApply = null;
                    numericPickerAllowed = null;
                    numericPickerLabel = null;
                    return;
                }
                menu.Show(Title(), Rows(), "Esc / Voltar: retornar ou cancelar");
                if (CharacterMenu.Back) Back();
            }
            catch (Exception error)
            {
                log(error.ToString());
                result = CharacterCreationStatus.Unavailable;
                try { Close(); } catch (Exception cleanup) { log(cleanup.ToString()); }
                Notification.PostTicker("Lumen Santé: editor interrompido. Consulte characters.log.", false, false);
            }
        }

        private string Title() => page == Page.List ? "Seus médicos" : page == Page.Delete ? "Confirmar exclusão" :
            page == Page.Discard ? "Descartar alterações?" : scene != null ?
            (uniformTitle ?? (editResetClothing ? "Novo Médico" : "Editar Médico")) : picked?.Name ?? "Médicos";

        private List<CharacterMenu.Row> Rows()
        {
            var rows = new List<CharacterMenu.Row>();
            void Action(string name, System.Action action) => rows.Add(new CharacterMenu.Row
            {
                Label = name, Select = action,
                Destructive = name.StartsWith("Excluir") || name.StartsWith("Confirmar exclusão") || name.StartsWith("Descartar"),
                Complete = name.StartsWith("Salvar") || name.StartsWith("Jogar"),
                Icon = CharacterMenuIcons.Action(name)
            });
            void Int(string name, int value, int minimum, int maximum, Action<int> set) => rows.Add(new CharacterMenu.Row
            {
                Label = name, Value = value < 0 ? "Nenhum" : value.ToString(),
                Icon = CharacterMenuIcons.Subject(name), NumericInput = true,
                Slider = name.StartsWith("Cor") || name == "Luzes", Number = value, Minimum = minimum, Maximum = maximum,
                Adjust = step => { set(Math.Max(minimum, Math.Min(maximum, value + step))); scene?.Changed(heritageChanged: page == Page.Heritage); },
                Select = () => BeginIntegerInput(name, value, minimum, Math.Max(minimum, maximum),
                    next => { set(next); scene?.Changed(heritageChanged: page == Page.Heritage); })
            });
            void Float(string name, float value, float minimum, float maximum, Action<float> set) => rows.Add(new CharacterMenu.Row
            {
                Label = name, Value = value.ToString("0.00"),
                Slider = true, Number = value, Minimum = minimum, Maximum = maximum,
                Icon = CharacterMenuIcons.Subject(name),
                Adjust = step => { set((float)Math.Round(Math.Max(minimum, Math.Min(maximum, value + step * .05f)), 2)); scene?.Changed(heritageChanged: page == Page.Heritage); }
            });
            if (page == Page.List)
            {
                Action("Criar médico", () => Edit(CharacterProfile.Create(NativeCharacterAppearance.Capture()), true));
                foreach (var profile in store.All())
                {
                    var item = profile;
                    Action(item.Name + (item.Id == activeId ? " · Ativo" : ""), () => { picked = item; Navigate(Page.Profile); });
                }
                Action("Fechar", () => { result = CharacterCreationStatus.Cancelled; Close(); });
            }
            else if (page == Page.Profile)
            {
                Action("Jogar com este médico", () =>
                {
                    if (startupCreation) { createdId = picked.Id; result = CharacterCreationStatus.Confirmed; }
                    else { SelectionReturnsFromEditor = false; selectionRestoresCharacter = true; pendingSelection = picked.Id; Close(); }
                });
                Action("Editar personagem", () => Edit(picked, false));
                Action("Excluir médico", () => Navigate(Page.Delete));
                Action("Voltar", () => Navigate(Page.List));
            }
            else if (page == Page.Delete)
            {
                Action("Cancelar", () => Navigate(Page.Profile));
                Action("Confirmar exclusão", () =>
                {
                    // Clear selection first. If profile deletion fails it remains selectable in the list.
                    if (ForgetSession != null && !ForgetSession(picked.Id)) throw new IOException("Não foi possível limpar a sessão do médico.");
                    if (ForgetVehicle != null && !ForgetVehicle(picked.Id)) throw new IOException("Não foi possível limpar o veículo do médico.");
                    if (!store.Delete(picked.Id))
                    {
                        if (RestoreVehicle != null && !RestoreVehicle(picked.Id))
                            log("Vehicle retirement rollback failed after doctor deletion refusal for " + picked.Id + ".");
                        throw new IOException(store.Error ?? "Não foi possível excluir.");
                    }
                    Academics.Delete(picked.Id);
                    if (!wallets.Delete(picked.Id)) log("Wallet cleanup unavailable for " + picked.Id + ": " + wallets.Error);
                    if (activeId == picked.Id)
                    {
                        activeId = null;
                        DoctorChanged?.Invoke(null);
                    }
                    Navigate(Page.List);
                });
            }
            else if (page == Page.Discard)
            {
                Action("Continuar editando", () => Navigate(Page.Editor));
                Action("Descartar alterações", Discard);
            }
            else if (page == Page.Editor && uniformSettings != null)
            {
                Action("Roupas", () => Navigate(Page.Clothing));
                Action("Acessórios", () => Navigate(Page.Props));
                Action("Copia do sexo oposto", CopyOppositeUniform);
                Action("Restaurar padrão", () =>
                {
                    draft.Appearance = uniformSettings.Preset(selectedUniform);
                    scene.ResetUniform(draft.Appearance);
                });
                Action("Salvar uniforme", SaveUniform);
                Action("Cancelar", () => Navigate(Page.Discard));
            }
            else if (page == Page.Editor)
            {
                Action("Nome: " + draft.Name, () =>
                {
                    Function.Call(Hash.DISPLAY_ONSCREEN_KEYBOARD, 1, "FMMC_KEY_TIP8", "", draft.Name, "", "", "", 32);
                    keyboard = true;
                });
                rows.Add(new CharacterMenu.Row { Label = "Modelo", Value = draft.Appearance.Female ? "Feminino" : "Masculino", Icon = "person",
                    Adjust = step => { draft.Appearance.Female = !draft.Appearance.Female; scene.Changed(true); } });
                Action("Ascendência", () => Navigate(Page.Heritage));
                Action("Traços faciais", () => Navigate(Page.Features));
                Action("Cabelo, olhos e pele", () => Navigate(Page.Appearance));
                Action("Roupas", () => Navigate(Page.Clothing));
                Action("Acessórios", () => Navigate(Page.Props));
                Action("Salvar personagem", Save);
                Action("Cancelar", () => Navigate(Page.Discard));
            }
            else
            {
                var a = draft.Appearance;
                int ped = scene.PedHandle;
                if (page == Page.Heritage)
                {
                    Int("Pai", a.Father, 0, 45, value => a.Father = value);
                    Int("Mãe", a.Mother, 0, 45, value => a.Mother = value);
                    Float("Semelhança", a.ShapeMix, 0, 1, value => a.ShapeMix = value);
                    Float("Tom de pele", a.SkinMix, 0, 1, value => a.SkinMix = value);
                }
                else if (page == Page.Features)
                {
                    string[] labels = { "Largura do nariz", "Altura do nariz", "Comprimento do nariz", "Perfil do nariz", "Ponta do nariz", "Desvio do nariz", "Altura das sobrancelhas", "Projeção das sobrancelhas", "Altura das maçãs", "Largura das maçãs", "Bochechas", "Abertura dos olhos", "Lábios", "Largura do maxilar", "Formato do maxilar", "Altura do queixo", "Projeção do queixo", "Covinha do queixo", "Formato do queixo", "Pescoço" };
                    for (int i = 0; i < labels.Length; i++) { int slot = i; Float(labels[i], a.Features[i], -1, 1, value => a.Features[slot] = value); }
                }
                else if (page == Page.Appearance)
                {
                    rows.Add(new CharacterMenu.Row
                    {
                        Label = "Cabelo",
                        Value = hairOptions.Length == 0 ? "Nenhum disponível" : a.Hair.ToString(),
                        Icon = CharacterMenuIcons.Subject("Cabelo"),
                        NumericInput = hairOptions.Length > 0,
                        Select = hairOptions.Length == 0 ? null : () => BeginIntegerInput("Cabelo", a.Hair,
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
                    Int("Cor do cabelo", a.HairColor, 0, colors, value => a.HairColor = value);
                    Int("Luzes", a.HairHighlight, 0, colors, value => a.HairHighlight = value);
                    Int("Cor dos olhos", a.EyeColor, 0, 31, value => a.EyeColor = value);
                    string[] labels = { "Marcas", "Barba", "Sobrancelhas", "Idade", "Maquiagem", "Blush", "Pele", "Sol", "Batom", "Pintas", "Pelos do peito", "Marcas do corpo", "Marcas extras" };
                    for (int i = 0; i < 13; i++)
                    {
                        int slot = i;
                        Int(labels[i], a.Overlays[i], -1, Function.Call<int>(Hash.GET_PED_HEAD_OVERLAY_NUM, i) - 1, value => a.Overlays[slot] = value);
                        Float("Intensidade · " + labels[i], a.Opacity[i], 0, 1, value => a.Opacity[slot] = value);
                        bool hairPalette = i == 1 || i == 2 || i == 4 || i == 10;
                        if (hairPalette || i == 5 || i == 8)
                            Int("Cor · " + labels[i], a.OverlayColors[i], 0,
                                Math.Max(0, Function.Call<int>(hairPalette ? Hash.GET_NUM_PED_HAIR_TINTS : Hash.GET_NUM_PED_MAKEUP_TINTS) - 1),
                                value => a.OverlayColors[slot] = value);
                    }
                }
                else if (page == Page.Clothing)
                {
                    string[] labels = { "", "Máscara", "", "Braços / luvas", "Calça", "Mochila", "Calçado", "Acessório", "Camisa", "Colete", "Estampa", "Jaqueta" };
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
                        rows.Add(PiecePicker("Textura · " + labels[i], a.Textures[i], textureOptions, value =>
                        { a.Textures[slot] = value; scene?.Changed(); }));
                    }
                }
                else if (page == Page.Props)
                {
                    int[] slots = { 0, 1, 2, 6, 7 }; string[] labels = { "Chapéu", "Óculos", "Brincos", "Relógio", "Pulseira" };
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
                            rows.Add(PiecePicker("Textura · " + labels[i], a.PropTextures[slot], textureOptions,
                                value => { a.PropTextures[slot] = value; scene?.Changed(); }));
                        }
                    }
                }
                Action("Voltar", () => Navigate(Page.Editor));
            }
            foreach (var row in rows) CharacterMenuIcons.SliderLabels(row);
            return rows;
        }
        private void Back()
        {
            if (page == Page.List) { result = CharacterCreationStatus.Cancelled; Close(); }
            else if (page == Page.Profile || page == Page.Delete) Navigate(Page.List);
            else if (page == Page.Editor) Navigate(Page.Discard);
            else Navigate(Page.Editor);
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
                    Function.Call(Hash.STOP_PLAYER_SWITCH);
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
                page = Page.Closed;
                draft = null;
                uniformSettings = null;
                uniformTitle = null;
            }
        }
        public void Dispose() => Close();
    }
}

