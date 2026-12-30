using System;
using System.Collections.Generic;
using System.IO;
using LumenSante;
using LumenSante.Persistence;
using LumenSante.Startup;
using LumenSante.Runtime;

internal static partial class Program
{
    private static int count;
    private static string root;
    private static void Assert(bool condition, string description)
    {
        if (!condition) throw new Exception(description);
        count++;
        Console.WriteLine("PASS " + description);
    }
    private static CharacterLocation Location(float x) => new CharacterLocation { X = x, Y = 20, Z = 30, Heading = 40 };
    private static CharacterSessionStore Store(string name) => new CharacterSessionStore(Path.Combine(root, name), _ => { });
    public static int Main()
    {
        root = Path.Combine(Path.GetTempPath(), "LumenSante-StartupChecks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Persistence();
            VisitChecks();
            PatientDiseaseChecks();
            SessionClockChecks();
            Success();
            FailureFlows();
            Creation();
            AuditRegressions();
            CharacterProfiles();
            DoctorWalletChecks();
            PhoneAppChecks();
            EstateChecks();
            HealthChecks();
            DutyChecks();
            ClinicalChecks();
            AgendaChecks();
            AcademicCalendarChecks();
            PhoneNotificationChecks();
            GameClockRateChecks();
            UniversityChecks();
            DoctorVehicleChecks();
            CharacterPreparation();
            MugshotStreaming();
            HudTextures();
            RuntimeEnvironmentChecks();
            Console.WriteLine(count + " checks passed. Fixtures: " + root);
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

}
