using System;
using System.Collections.Generic;
using System.Linq;

namespace LumenSante.Apps
{
    internal sealed class PhoneAppRegistration
    {
        internal string Id { get; }
        internal string Name { get; }
        internal string Icon { get; }
        internal Func<IPhoneApp> Create { get; }

        internal PhoneAppRegistration(string id, string name, Func<IPhoneApp> create, string icon = null)
        {
            Id = id;
            Name = name;
            Create = create;
            Icon = icon;
        }
    }

    internal sealed class PhoneAppRegistry
    {
        private readonly List<PhoneAppRegistration> apps = new List<PhoneAppRegistration>();

        internal PhoneAppRegistry(Persistence.HealthSettings health = null, Action<Persistence.StaffUniform> edit = null)
        {
            Register(new PhoneAppRegistration(MazeBank.MazeBankApp.AppId, MazeBank.MazeBankApp.AppName,
                () => new MazeBank.MazeBankApp(), "mazebank.png"));
            Register(new PhoneAppRegistration("ulsa", "ULSA", () => new Ulsa.UlsaApp(), "ulsa_logo.png"));
            Register(new PhoneAppRegistration("ride4u", "Ride4U", () => new Ride4u.Ride4uApp(), "ride4u_logo.png"));
            Register(new PhoneAppRegistration("lshp", "LSHP", () => new LshpApp(health, edit), "lshp.png"));
            Register(new PhoneAppRegistration("phone-agenda", "Agenda", () => new AgendaApp(), "agenda.png"));
            Register(new PhoneAppRegistration("ls-real-estate", "LS Real Estate", () => new EstateApp(), "estate.png"));
        }

        internal IReadOnlyList<PhoneAppRegistration> Apps => apps.AsReadOnly();

        internal void Register(PhoneAppRegistration registration)
        {
            if (registration == null || string.IsNullOrWhiteSpace(registration.Id) ||
                string.IsNullOrWhiteSpace(registration.Name) || registration.Create == null)
                throw new ArgumentException("A phone app registration requires an ID, name and factory.", nameof(registration));
            if (apps.Any(app => string.Equals(app.Id, registration.Id, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("A phone app with ID '" + registration.Id + "' is already registered.");
            apps.Add(registration);
        }

        internal IPhoneApp Create(string id)
        {
            var registration = apps.FirstOrDefault(app => string.Equals(app.Id, id, StringComparison.OrdinalIgnoreCase));
            if (registration == null) throw new KeyNotFoundException("Phone app is not registered: " + id);
            var instance = registration.Create();
            if (instance == null) throw new InvalidOperationException("Phone app factory returned no instance: " + id);
            if (!string.Equals(instance.Id, registration.Id, StringComparison.Ordinal) ||
                !string.Equals(instance.Name, registration.Name, StringComparison.Ordinal))
            {
                instance.Dispose();
                throw new InvalidOperationException("Phone app instance does not match its registration: " + id);
            }
            return instance;
        }
    }
}
