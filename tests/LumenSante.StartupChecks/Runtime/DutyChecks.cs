using System;
using System.IO;
using System.Linq;
using LumenSante;
using LumenSante.Apps;
using LumenSante.Persistence;

internal static partial class Program
{
    static void DutyChecks()
    {
        var dir = Path.Combine(root,"duty-tests");
        var monday = new DateTime(2013,12,30);
        var staff = Staff.Create();
        Array.Reverse(staff.Members);
        Assert(Staff.Valid(staff) && Staff.Names("First").Length == 100 && Staff.Names("Last").Length == 100,
            "Duty name lists and unique staff identities survive reordering");
        var file = Path.Combine(dir,"staff.json");
        Staff LoadStaff() => new DutyStore<Staff>(file,Staff.Create,Staff.Valid).Data;
        Assert(LoadStaff().Members.First().Name == LoadStaff().Members.First().Name, "Roster persisted");
        for (int i = 0; i < 3000; i++)
        {
            var date = monday.AddDays(i);
            foreach (int hour in new[] {6,14,22})
            {
                var start = date.AddHours(hour);
                var team = staff.Active(start).ToArray();
                if (Staff.Start(start.AddHours(8).AddTicks(-1)) != start ||
                    team.Count(m => m.Role == StaffRole.Doctor) != 5 ||
                    team.Count(m => m.Role == StaffRole.Receptionist) != 5 ||
                    team.Count(m => m.Role == StaffRole.Nurse) != 5 ||
                    team.Count(m => m.Role == StaffRole.Surgeon) < 2 ||
                    team.Any(m => m.Hour != hour || m.Female != m.Uniform.Female || m.Uniform.Role != m.Role))
                    throw new Exception("Duty coverage " + start);
            }
        }
        Assert(staff.Members.All(m => Enumerable.Range(0,7).Count(i => m.Works(monday.AddDays(i))) == 5 &&
            !m.Works(monday.AddDays(m.FirstOff-1)) && !m.Works(monday.AddDays(m.FirstOff))),
            "9000 shifts cover all roles, overnight boundaries and paired rest days");
        var posts = new ShiftReservations();
        posts.Change(staff,monday);
        Assert(posts.Available("Nurse", _ => false) == null, "Missing uniforms leave staff positions free");
        var first = posts.Available("Nurse");
        posts.Take("a",first);
        Assert(posts.Available("Nurse") != first && posts.Available("Unknown") == null,"Staff reservations exclude duplicates and unsupported roles");
        posts.Release("a");
        Assert(posts.Available("Nurse") == first,"Failed spawn releases staff");
        posts.Take("a",first);
        posts.Change(staff,monday.AddHours(6));
        Assert(!posts.Team.Contains(first),"Shift change retires outgoing employee");
        posts.Clear();
        posts.Change(null,default);
        Assert(posts.Available("Nurse") == null,"Hospital unload clears staff");
        var outfit = new DutyOutfit();
        int restores = 0;
        for (int i=0;i<5;i++)
        {
            outfit.Change(() => {}, () => restores++);
            outfit.Restore();
            outfit.Restore();
        }
        try { outfit.Change(() => throw new InvalidOperationException(), () => restores++); }
        catch (InvalidOperationException) {}
        Assert(!outfit.Equipped && restores == 6,"Outfit cleanup once per interruption including failed application");

        string a = Guid.NewGuid().ToString("N"), b = Guid.NewGuid().ToString("N");
        var phone = new PhoneNotificationService();
        phone.BeginSession(a);
        var schedule = new DutySchedule(dir);
        var none = Array.Empty<AgendaEvent>();
        void Tick(DateTime time) => schedule.Update(time,none,phone);
        schedule.Select(a);
        Tick(monday);
        var events = schedule.Events(a,monday).ToArray();
        var startTime = events.First().Start;
        Assert(events.Length == 20 && events.All(e => e.Valid(a,"career") && e.End == e.Start.AddHours(8) &&
            e.Target == AgendaTarget.Hospital) && events.Select(e => e.Instance).Distinct().Count() == 20,"28 day medical agenda with unique shifts");
        var feed = new AgendaFeed();
        feed.Register("career",schedule.Events);
        Assert(feed.Read(a,monday,out var warning).Length == 20 && warning == "" && !schedule.Events(b,monday).Any(),"Career feed isolated");
        var prep = startTime.AddMinutes(-30);
        for(int i=0;i<50;i++) phone.Push(a,"ulsa","Full","Queue",null);
        Tick(prep);
        phone.Clear();
        phone.BeginSession(a);
        Tick(prep);
        Tick(prep);
        Assert(phone.ActiveCount == 1,"Full queue retries within reminder minute");
        schedule.Select(null);
        schedule.Select(a);
        phone.Clear();
        phone.BeginSession(a);
        Tick(prep);
        Assert(phone.ActiveCount == 0 && schedule.Current(startTime.AddTicks(-1)) == null,"Reload does not repeat reminders or open early");
        schedule.Enter(prep,true);
        Assert(schedule.Extra && schedule.Working,"Early locker entry is overtime");
        schedule.Leave(prep.AddMinutes(10));
        Assert(!schedule.Working && schedule.Events(a,prep.AddMinutes(10)).Single(e => e.Title == "Overtime").End == prep.AddMinutes(10),
            "Manual overtime exit recorded");
        Tick(startTime);
        schedule.Enter(startTime,false);
        Assert(phone.ActiveCount == 1 && schedule.Current(startTime).In == 0,"Start notice and uniform required");
        var allowed = startTime.AddMinutes(30);
        schedule.Enter(allowed,true);
        schedule.Enter(startTime,true);
        Assert(schedule.Current(startTime).In == allowed.Ticks,"Inclusive tolerance and unique entry");
        Tick(startTime.AddHours(8));
        schedule.Select(b);
        Tick(monday);
        Assert(!schedule.Events(a,monday).Any() && schedule.Current(startTime).In == 0,"Profile switch isolates entry records");
        schedule.Select(a);
        Tick(startTime.AddDays(7));
        var history = schedule.Events(a,startTime.AddDays(7)).ToArray();
        Assert(history.Single(e => e.Instance == events.First().Instance).Status == AgendaStatus.Completed && events.All(e => history.Count(h => h.Instance == e.Instance) == 1),
            "Duty completion and stable rolling horizon across year boundary");

        AgendaEvent Academic(string category,int hour) => new AgendaEvent(b,"ulsa",hour.ToString(),category,"ULSA",
            monday.AddHours(hour),monday.AddHours(hour+4));
        var lessons = new[] { Academic("Aulas",8), Academic("Aulas",13) };
        Assert(DutySchedule.Compatible(startTime,lessons) && !DutySchedule.Compatible(monday.AddHours(6),lessons),
            "Duty leaves at least one ULSA class free");
        schedule.Select(b);
        schedule.Update(monday,new[] { Academic("Provas",13), Academic("Eventos",19) },phone);
        Assert(!schedule.Events(b,monday).Any(e => e.Start.Date == monday),"Official exam and event protected");
        var late = new DutySchedule(dir);
        var c = Guid.NewGuid().ToString("N");
        late.Select(c);
        var arrival = monday.AddDays(3).AddHours(18);
        late.Update(arrival,none,phone);
        Assert(late.IsRegular(arrival) && late.Events(c,arrival).All(e => e.End > arrival), "First session includes ongoing shift without historical absences");
        for (int week = 0; week < 10; week++)
        {
            var date = monday.AddDays(7*(week+1));
            var conflict = date.AddDays(week%5).AddHours(18);
            late.Update(date,new[] { new AgendaEvent(c,"events","evt","Eventos","ULSA",conflict,conflict.AddHours(4)) }, phone);
            var current = late.Events(c,date).Where(e => e.Start >= date && e.Start < date.AddDays(7)).ToArray();
            var off = Enumerable.Range(0,7).Where(i => !current.Any(e => e.Start.Date == date.AddDays(i))).ToArray();
            Assert(current.Length == 5 && off[1] == off[0]+1 && current.All(e => e.End <= conflict || e.Start >= conflict.AddHours(4)),
                "Player weekly coverage and rest after new ULSA event " + week);
        }
        var path = Path.Combine(dir,"duty",b + ".json");
        File.WriteAllText(path,"{");
        schedule.Select(null);
        schedule.Select(b);
        Assert(schedule.Owner == b,"Duty book backup recovery");
        File.WriteAllText(path,"{\"Version\":3}");
        schedule.Select(null);
        try { schedule.Select(b); } catch (NotSupportedException) {}
        Assert(schedule.Owner == null && File.ReadAllText(path).Contains("3"),"Future duty schema preserved");
        var legacy = Guid.NewGuid().ToString("N");
        var oldFile = Path.Combine(dir,"duty",legacy + ".json");
        File.WriteAllText(oldFile,"{\"Version\":1,\"Owner\":\"" + legacy + "\",\"Days\":[]}");
        schedule.Select(legacy);
        Tick(monday);
        var delayed = startTime.AddMinutes(36);
        Assert(schedule.IsRegular(delayed) && schedule.Events(legacy,delayed).First().Status == AgendaStatus.Scheduled,
            "14:36 locker and agenda still offer the 14-22 shift");
        var boundary = startTime.AddHours(8);
        Assert(schedule.IsRegular(boundary.AddTicks(-1)) && !schedule.IsRegular(boundary) &&
            schedule.Events(legacy,boundary).First().Status == AgendaStatus.Missed,"Absence only at the exclusive shift end");
        schedule.Enter(delayed,true);
        schedule.Select(null);
        schedule.Select(legacy);
        Assert(!schedule.Extra && schedule.Current(delayed).In == delayed.Ticks && schedule.Working,
            "Late regular entry survives reload");
        Tick(boundary);
        schedule.Enter(boundary,true);
        Assert(schedule.Extra && schedule.Events(legacy,boundary).Single(e => e.Start == startTime).Status == AgendaStatus.Completed,
            "Overtime begins outside the regular shift");
        schedule.Select(null);
        schedule.Select(legacy);
        Assert(schedule.Extra && File.ReadAllText(oldFile).Contains("\"Version\":2"),"V1 upgrade and pending overtime reload");
        var clockOut=boundary.AddMinutes(15);
        Assert(schedule.Working && schedule.Current(delayed).Out==0,"Scheduled end keeps duty open until locker exit");
        schedule.Leave(clockOut);
        Assert(!schedule.Working && schedule.Current(delayed).Out==clockOut.Ticks,"Locker exit records actual overtime");
        schedule.Enter(clockOut.AddMinutes(1),true);
        Tick(startTime.AddDays(1));
        Assert(!schedule.Extra && schedule.Working,"Overtime ends when regular duty starts");
        var exit = startTime.AddDays(1).AddHours(2);
        schedule.Leave(exit);
        schedule.Leave(exit.AddMinutes(1));
        Assert(!schedule.Working && schedule.Current(exit).Out == exit.Ticks,"Regular early exit is idempotent");
        var blocked = Path.Combine(dir,"blocked");
        File.WriteAllText(blocked,"x");
        try { new DutySchedule(blocked).Select(a); throw new Exception("Unexpected duty write"); }
        catch (IOException) { Assert(true,"Failed duty write rejected"); }
    }
}
