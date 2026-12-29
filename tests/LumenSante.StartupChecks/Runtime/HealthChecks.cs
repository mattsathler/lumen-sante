using System;
using System.Drawing;
using System.IO;
using System.Linq;
using LumenSante.Apps;
using LumenSante.Interface;
using LumenSante.Persistence;

internal static partial class Program
{
    private static void HealthChecks()
    {
        string folder = Path.Combine(root, "health");
        string assets = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LumenSante", "assets");
        string presets = Path.Combine(folder, "assets", "lshp");
        Directory.CreateDirectory(presets);
        foreach (string file in Directory.GetFiles(Path.Combine(assets, "lshp"), "*.json"))
            File.Copy(file, Path.Combine(presets, Path.GetFileName(file)));
        string id = Guid.NewGuid().ToString("N");
        string other = Guid.NewGuid().ToString("N");
        string profile = Path.Combine(folder, "lshp", id);
        HealthSettings Load()
        {
            var result = new HealthSettings(folder);
            result.Select(id);
            return result;
        }
        var settings = Load();
        IHealthSettings reader = settings;
        Assert(settings.Warning == null && reader.PatientLimit == 20 && reader.Frequency == CalloutFrequency.Medium,
            "LSHP starts with bundled presets and defaults");
        var doctor = new StaffUniform(StaffRole.Doctor, false);
        var nurse = new StaffUniform(StaffRole.Nurse, true);
        var surgeon = new StaffUniform(StaffRole.Surgeon, false);
        Assert(settings.Preset(doctor).Clothing[11] == 140 && settings.Preset(doctor).Textures[8] == 11
            && settings.Preset(doctor.Opposite).Clothing[11] == 58 && settings.Preset(doctor.Opposite).Textures[11] == 7,
            "LSHP doctor presets");
        Assert(settings.Preset(nurse).Clothing[4] == 111 && settings.Preset(nurse).Textures[11] == 14
            && settings.Preset(nurse.Opposite).Clothing[4] == 104 && settings.Preset(nurse.Opposite).Textures[11] == 14,
            "LSHP nurse presets");
        Assert(settings.Preset(surgeon).Clothing[11] == 404 && settings.Preset(surgeon).Textures[11] == 12
            && settings.Preset(surgeon.Opposite).Clothing[11] == 428 && settings.Preset(surgeon.Opposite).Textures[11] == 12,
            "LSHP surgeon presets");
        var reception = new StaffUniform(StaffRole.Receptionist,false);
        Assert(settings.Preset(reception).Clothing[11] == 4 && settings.Preset(reception.Opposite).Clothing[11] == 58
            && settings.Preset(reception.Opposite).Clothing[8] == 21,
            "LSHP reception presets");
        foreach (StaffRole role in Enum.GetValues(typeof(StaffRole)))
        {
            foreach (bool female in new[] { false, true })
            {
                var uniform = new StaffUniform(role, female);
                var draft = reader.Uniform(uniform);
                int pants = female ? 43 : 42;
                draft.Clothing[4] = pants;
                draft.Props[0] = female ? 4 : 3;
                Assert(draft.Female == female && reader.Uniform(uniform).Clothing[4] != pants &&
                    settings.SaveUniform(uniform, draft), "Detached draft for " + uniform.FileKey);
                draft.Female = !female;
                Assert(!settings.SaveUniform(uniform, draft), "Reject mismatched model for " + uniform.FileKey);
            }
            var restored = Load();
            foreach (bool female in new[] { false, true })
            {
                var key = new StaffUniform(role, female);
                var saved = restored.Uniform(key);
                Assert(saved.Female == female && saved.Props[0] == (female ? 4 : 3)
                    && saved.Clothing[4] == (female ? 43 : 42) && reader.Uniform(key).Female == female
                    && saved.Palettes[8] == restored.Preset(key).Palettes[8],
                    "LSHP isolates saved model and accessories for " + key.FileKey);
                var source = restored.Uniform(key.Opposite);
                source.Textures[4] = 2;
                source.Palettes[4] = 3;
                source.PropTextures[0] = 1;
                source.Props[1] = -1;
                saved.Props[1] = 5;
                Assert(saved.CopyUniformFrom(source, (slot, item) => source.Textures[slot] + 1, (slot, item) => 2)
                    && saved.Female == female && saved.Clothing[4] == (female ? 42 : 43)
                    && saved.Textures[4] == 2 && saved.Palettes[4] == 3 && saved.Props[0] == (female ? 3 : 4)
                    && saved.PropTextures[0] == 1 && saved.Props[1] == -1
                    && restored.Uniform(key).Clothing[4] == (female ? 43 : 42),
                    "Copy opposite uniform into detached draft for " + key.FileKey);
                saved.Clothing[4] = 7;
                Assert(!saved.CopyUniformFrom(source, (slot, item) => slot == 4 ? 0 : source.Textures[slot] + 1, (slot, item) => 1)
                    && saved.Clothing[4] == 7 && saved.PropTextures[0] == 0 && source.PropTextures[0] == 1,
                    "Unavailable items and textures handled for " + key.FileKey);
            }
        }
        int?[] minutes = { null, 60, 30, 15 };
        foreach (CalloutFrequency level in Enum.GetValues(typeof(CalloutFrequency)))
            Assert(settings.SetFrequency(level) && reader.Frequency == level && Load().Frequency == level
                && reader.CalloutIntervalMinutes == minutes[(int)level],
                "LSHP persists frequency " + level);
        Assert(!settings.SetFrequency((CalloutFrequency)99) && !settings.SetLimit(-1) && !settings.SetLimit(41)
            && settings.SetLimit(40) && Load().PatientLimit == 40, "LSHP rejects unknown values and accepts upper bound");
        StaffUniform? opened = null;
        var app = new PhoneAppRegistry(settings, uniform => opened = uniform).Create("lshp");
        var context = new PhoneAppContext(id, "Ana", null);
        app.Open(context);
        app.Update(context);
        using (var header = Image.FromFile(Path.Combine(assets, "phone", "lshp_header.png")))
        using (var page = LshpArtwork.Render((LshpView)app.View, header))
        using (var icon = Image.FromFile(Path.Combine(assets, "phone", "lshp.png")))
        {
            Assert(icon.Width == icon.Height && page.Width == 512 && page.Height == 1024, "LSHP renders with packaged logos");
            page.Save(Path.Combine(folder, "preview.png"), System.Drawing.Imaging.ImageFormat.Png);
        }
        bool Click(int x, int y) => app.HandleInput(new PhoneAppInput(x, y, 0));
        var visitId=Guid.NewGuid().ToString("N");
        Assert(settings.RecordDischarge(id,visitId,"Morgan Bell",true,DateTime.Today) &&
            settings.RecordDischarge(id,visitId,"Morgan Bell",true,DateTime.Today) &&
            settings.RecordDischarge(id,Guid.NewGuid().ToString("N"),"Jamie Walker",false,DateTime.Today) &&
            Load().Notices.Select(n=>n.Success).SequenceEqual(new[]{false,true}),
            "LSHP reload preserves both discharge outcomes without duplicates");
        app.Update(context);
        Assert(Click(175,LshpView.TabTop+20) && ((LshpView)app.View).Notifications &&
            ((LshpView)app.View).Notices.Length==2,"LSHP notifications remain available off duty");
        Click(260, LshpView.TabTop + 20);
        Assert(!Click(315, 220) && Click(40, 220) && reader.PatientLimit == 39 && Click(40, LshpView.FrequencyTop + 20)
            && reader.Frequency == CalloutFrequency.None, "LSHP controls update live consumers independently");
        Assert(settings.SetLimit(0) && !Click(40, 220) && Load().PatientLimit == 0, "LSHP accepts zero and prevents underflow");
        app.HandleInput(new PhoneAppInput(180, 400, 1));
        app.HandleInput(new PhoneAppInput(180, 400, 1));
        foreach (StaffRole role in Enum.GetValues(typeof(StaffRole)))
        {
            int y = LshpView.UniformTop + 18 + (int)role * LshpView.Pitch - ((LshpView)app.View).Scroll;
            Assert(Click(170, y) && opened?.Role == role && !opened.Value.Female, "Male editor for " + role);
            Assert(Click(280, y) && opened?.Role == role && opened.Value.Female, "Female editor for " + role);
        }
        settings.Select(other);
        Assert(!Click(315, 220) && reader.PatientLimit == 20 && reader.Frequency == CalloutFrequency.Medium
            && reader.Uniform(doctor).Clothing[4] != 42, "LSHP isolates doctors and denies stale input");
        app.Back();
        app.Close();
        app.Dispose();
        Assert(app.View == null && !Click(170, 440), "LSHP revokes actions after disposal");
        File.Copy(Path.Combine(presets, "Nurse.Male.json"), Path.Combine(presets, "Doctor.Male.json"), true);
        Assert(Load().Uniform(doctor).Clothing[4] == 42, "Updated presets preserve customized uniforms");
        File.Copy(Path.Combine(profile, "Nurse.Male.json"), Path.Combine(profile, "Nurse.Female.json"), true);
        File.WriteAllText(Path.Combine(profile, "patients.json"), "{\"Version\":1,\"Value\":41}");
        File.WriteAllText(Path.Combine(profile, "callouts.json"), "{\"Version\":2,\"Value\":\"High\"}");
        settings = Load();
        Assert(settings.Warning != null && settings.PatientLimit == 20 && settings.Uniform(nurse).Clothing[4] != 43
            && settings.Uniform(surgeon).Clothing[4] == 42 && settings.SaveUniform(nurse, settings.Preset(nurse)),
            "LSHP recovers individual corrupt files without touching other categories");
        Assert(Load().Uniform(new StaffUniform(StaffRole.Nurse, false)).Clothing[4] == 42 &&
            Load().Uniform(nurse).Female, "Reset affects only selected model");
        Assert(!settings.SetFrequency(CalloutFrequency.Low) && File.ReadAllText(Path.Combine(profile, "callouts.json")).Contains("High"),
            "LSHP preserves future versions");
        File.WriteAllText(Path.Combine(profile, "callouts.json"), "{\"Version\":1,\"Value\":\"Urgent\"}");
        settings = Load();
        Assert(settings.Frequency == CalloutFrequency.Medium && settings.SetFrequency(CalloutFrequency.High)
            && Load().Frequency == CalloutFrequency.High, "Unknown LSHP callout level can be repaired");
        settings.Select(other);
        File.WriteAllText(Path.Combine(folder, "lshp", other), "blocked");
        using (var failed = new PhoneAppRegistry(settings, null).Create("lshp"))
        {
            failed.Open(new PhoneAppContext(other, "Bia", null));
            Assert(failed.Dialogs.Current == null, "Profile switch clears LSHP warnings from the prior doctor");
            failed.HandleInput(new PhoneAppInput(260, LshpView.TabTop + 20, 0));
            failed.HandleInput(new PhoneAppInput(300, 220, 0));
            Assert(failed.Dialogs.Current?.Title == "Save failed" && settings.PatientLimit == 20 && failed.View != null,
                "Failed LSHP writes preserve settings and leave app usable");
        }
    }
}
