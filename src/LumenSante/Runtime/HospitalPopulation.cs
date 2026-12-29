using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

using LumenSante.Characters;
using LumenSante.Persistence;

namespace LumenSante.Runtime
{
    internal sealed partial class HospitalPopulation
    {
        private enum Phase { Loading, Arriving, Occupied, Leaving }

        private sealed class Place
        {
            public string Id, Zone, Scene, Role;
            public Vector3 Pose, Gate, Start;
            public float Heading;
            public int Retry;
            public bool IsBed => Scene == "Bed" || Scene == "RaisedBed";

            public Place(ImagingSession.Room room)
            {
                Id=room.Kind;
                Scene="Bed";
                Heading=175f;
                Pose=room.Table;
                Gate=room.Gate;
            }

            public Place(string line)
            {
                var fields = line.Split('\t');
                float Read(int index) => float.Parse(fields[index], CultureInfo.InvariantCulture);
                Id = fields[0];
                Zone = fields[1];
                // The four clinic couches use a seated pose at the edge of the mattress.
                Scene = Zone=="Couch" && fields[2]=="Seat" ? "RaisedBed" : fields[2];
                Role = fields[3];
                Pose = new Vector3(Read(4), Read(5), Read(6));
                Heading = Read(7);
                Gate = new Vector3(Read(8), Read(9), Read(12));
                Start = new Vector3(Read(10), Read(11), Read(12));
            }
        }

        private sealed class Actor
        {
            public Place Place, Departing;
            public Employee Employee;
            public DateTime Shift;
            public Phase Phase;
            public int Since;
            public int Duration;
            public Model Model;
            public CharacterAppearance Uniform;
            public Ped Ped;
            public Vector3 Exit;
            public int WalkRetries;
            public string Dictionary, Clip;
            public bool BedAligned;
            public Func<int,bool> Returning;
            public Visit Visit;
            public string VisitId => Visit?.Id;
            public int NextWalk, LastMove, LastVisitTick, NextExchange;
            public Vector3 LastPosition;
            public bool Evaluated, TemperatureTaken, BloodTaken, FluidsTaken, Treated, CasePausedLogged;
        }

        private readonly Action<string> log;
        private readonly Random random = new Random();
        private readonly List<Actor> actors = new List<Actor>();
        private readonly List<Place> places = new List<Place>();
        private static readonly string[] patientModels = {
            "a_m_m_eastsa_01", "a_m_y_beach_02", "a_m_m_hillbilly_02",
            "a_f_y_runner_01", "a_f_y_fitness_01", "a_f_y_yoga_01"
        };
        private static readonly string[] visitorModels = {
            "a_m_y_business_01", "a_f_y_business_02", "a_m_m_bevhills_01", "a_f_m_bevhills_01",
            "a_m_y_hipster_01", "a_f_y_hipster_02", "a_m_m_genfat_01", "a_m_y_stbla_01",
            "a_m_m_eastsa_01", "a_f_y_eastsa_01", "a_m_y_latino_01", "a_m_o_genstreet_01"
        };
        private readonly IHealthSettings health;
        private readonly Dictionary<bool,int[]> staffHair = new Dictionary<bool,int[]>();
        private int PatientLimit => health.PatientLimit;
        private const int VisitorLimit = 12;
        private readonly ShiftReservations posts = new ShiftReservations();
        private Employee[] team => posts.Team;
        private DateTime shift => posts.Start;
        private int Capacity => PatientLimit + HealthSettings.ClinicQueueMaximum + VisitorLimit + team.Length;
        internal bool Available => initialized && interior != 0;
        internal int NpcVisits => visits.NpcVisitCount;
        private Actor reserved;
        internal Ped BloodPatient(string visit, out string scene)
        {
            scene = reserved?.Place.Scene;
            bool bloodRecorded=reserved?.Visit?.PlayerClinicalCase?.Exams?.Any(
                item=>item.ExamId==PlayerDiagnosticCatalog.Blood)==true;
            return reserved != null && reserved.Place.IsBed && reserved.Place.Zone!="Couch" && reserved.Place.Role=="Patient" &&
                reserved.VisitId == visit && !reserved.BloodTaken &&
                !bloodRecorded &&
                reserved.Phase == Phase.Occupied && actors.Contains(reserved) &&
                reserved.Ped.Exists() && !reserved.Ped.IsDead ? reserved.Ped : null;
        }
        internal bool CanMeasureTemperature(string visit,Vector3 doctor)
        {
            const float reach=1.85f;
            return actors.Any(actor=>actor.VisitId==visit && !InNursingCare(actor) &&
                actor.Visit.PlayerClinicalCase!=null && actor.Place.Role=="Patient" &&
                (actor.Place.Scene=="Bed" || actor.Place.Zone=="Couch") &&
                actor.BedAligned && actor.Returning==null && actor.Phase==Phase.Occupied &&
                actor.Visit.PlayerClinicalCase.PendingExamId==null &&
                (actor.Visit.PlayerClinicalCase.Status==PlayerClinicalStatus.Called ||
                    actor.Visit.PlayerClinicalCase.Status==PlayerClinicalStatus.Ward) &&
                (actor.Visit.Stage==VisitStage.Care || actor.Visit.Stage==VisitStage.Consulting) &&
                !actor.TemperatureTaken && actor.Visit.PlayerClinicalCase.Exams.All(exam=>
                    exam.ExamId!=PlayerDiagnosticCatalog.Temperature) &&
                actor.Ped.Exists() && !actor.Ped.IsDead && doctor.DistanceTo(actor.Place.Gate)<=reach);
        }
        internal Vector3 BedSide(Vector3 doctor,out Vector3 seat)
        {
            var p=reserved.Place;
            double angle=p.Heading*System.Math.PI/180;
            var side=new Vector3((float)System.Math.Cos(angle),(float)System.Math.Sin(angle),0);
            float lateral=Vector3.Dot(side,p.Gate-p.Pose);
            bool foot=System.Math.Abs(lateral)<.25f;
            if(foot) lateral=Vector3.Dot(side,doctor-p.Pose);
            var forward=Vector3.Cross(Vector3.WorldUp,side);
            if(lateral<0) side=-side;
            seat=p.Pose+side*.36f+forward*(foot?.48f:0f);
            return side;
        }
        internal void ReturnToBed(Ped patient,Func<int,bool> restore)
        {
            if(reserved?.Ped==patient) reserved.Returning=restore;
        }
        internal void ReleasePatient() => reserved = null;
        internal Ped ImagingPatient(string visit, out Vector3 gate, out bool bed)
        {
            gate=default;
            bed=false;
            var a=reserved;
            if(a==null || a.VisitId!=visit || a.Place.Role!="Patient" || a.Returning!=null ||
                a.Phase!=Phase.Occupied || !actors.Contains(a) || !a.Ped.Exists() || a.Ped.IsDead) return null;
            gate=a.Place.Gate;
            bed=a.Place.IsBed;
            return a.Ped;
        }

        internal bool UsesAnimation(string dictionary) => jobs.Any(j=>j.Pose?.Dictionary==dictionary) ||
            actors.Any(a=>a.Dictionary==dictionary);

        bool BedAvailable(Actor actor,Place place) =>
            !NursingStation(place) && place.IsBed && place.Role=="Patient" &&
            !visits.Taken(place.Id,actor.Visit) && !actors.Any(a=>a!=actor && a.Place==place) &&
            !PlaceTaken(place,actor.Ped);

        internal bool FindReturnBed(string visit,Vector3 player,out string id,out Vector3 gate,out bool couch)
        {
            couch=false;
            id=null;
            gate=default;
            var actor=reserved;
            if(actor==null || actor.VisitId!=visit) return false;
            float nearest=2.2f;
            foreach(var place in places)
            {
                if(!place.IsBed || Math.Abs(player.Z-place.Pose.Z)>1.5f) continue;
                // Adjacent offices have back-to-back couches separated by a wall.
                if(place.Zone=="Couch" && Vector3.Dot(player-place.Pose,
                    new Vector3(place.Gate.X-place.Pose.X,place.Gate.Y-place.Pose.Y,0))<0) continue;
                // Either side of the bed is usable. Only the patient walks to the navmesh gate.
                float distance=Math.Min(player.DistanceTo2D(place.Pose),player.DistanceTo2D(place.Gate));
                if(distance>=nearest || !BedAvailable(actor,place)) continue;
                nearest=distance;
                id=place.Id;
                gate=place.Gate;
                couch=place.Zone=="Couch";
            }
            return id!=null;
        }

        internal bool SettleAtBed(string visit,string id)
        {
            var actor=reserved;
            var place=places.FirstOrDefault(p=>p.Id==id);
            if(actor==null || actor.VisitId!=visit || place==null || !BedAvailable(actor,place)) return false;
            var ped=actor.Ped;
            string dictionary=BedDictionary(place);
            if(!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED,dictionary))
            {
                Function.Call(Hash.REQUEST_ANIM_DICT,dictionary);
                return false;
            }
            bool saved = actor.Visit.PlayerClinicalCase == null
                ? visits.Move(actor.Visit,VisitStage.Care,place.Id)
                : visits.SettlePlayerAtBed(visit,place.Id);
            if (!saved) return false;
            var previous=actor.Dictionary;
            actor.Place=place;
            SetBedAnimation(actor);
            actor.BedAligned=false;
            // Occupy hides the pose setup until AlignBed has corrected the heading and pelvis.
            Occupy(actor,Game.GameTime,false);
            var target=place.Pose;
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,ped.Handle,target.X,target.Y,target.Z,true,true,true);
            reserved=null;
            if(previous!=null && previous!=LyingDictionary && !UsesAnimation(previous))
                Function.Call(Hash.REMOVE_ANIM_DICT,previous);
            return true;
        }

        internal void ReturnFromImaging(string visit, Vector3? dismount)
        {
            var a=reserved;
            if(a==null || a.VisitId!=visit) return;
            reserved=null;
            var ped=a.Ped;
            if(!ped.Exists()) return;
            ped.IsPositionFrozen=false;
            if(ped.IsDead) return;
            Function.Call(Hash.CLEAR_PED_TASKS,ped.Handle);
            void Return(int now)
            {
                ped.IsPositionFrozen=false;
                a.BedAligned=false;
                a.NextWalk=a.WalkRetries=0;
                a.LastPosition=ped.Position;
                a.LastMove=a.Since=now;
                a.Phase=Phase.Arriving;
                // A cancellation can arrive while the original chair scenario is still ending.
                if(a.Place.Scene=="Seat" && Function.Call<bool>(Hash.IS_PED_USING_ANY_SCENARIO,ped.Handle))
                    a.Departing=a.Place;
                else Walk(ped,a.Place.Gate);
            }
            int start=Game.GameTime;
            var from=ped.Position;
            if(!dismount.HasValue || from.DistanceTo(dismount.Value)>2.2f)
            {
                Return(start);
                return;
            }
            ped.IsPositionFrozen=true;
            a.Returning=now=>
            {
                if(!ped.Exists()) return true;
                if(ped.IsDead) { ped.IsPositionFrozen=false; return true; }
                float t=Math.Min(1f,(now-start)/1000f);
                var p=from+(dismount.Value-from)*(t*t*(3-2*t));
                Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,ped.Handle,p.X,p.Y,p.Z,true,true,true);
                if(t<1) return false;
                Return(now);
                return true;
            };
        }
        internal bool ReservePatient(string visit)
        {
            var actor=actors.FirstOrDefault(a=>visit!=null && a.VisitId==visit && !InNursingCare(a) &&
                (a.Visit.Stage==VisitStage.Care || a.Visit.PlayerClinicalCase?.Status==PlayerClinicalStatus.Called) &&
                a.Phase==Phase.Occupied &&
                a.Ped.Exists() && !a.Ped.IsDead);
            if(actor==null) return false;
            reserved=actor;
            return true;
        }
        internal bool Inside(Ped ped) => Available && InsideHospital(ped);
        internal string NearbyPatient(Vector3 player, string sample, string requestedVisit, out Vector3 point, out string place,
            out bool available, out bool alreadyDone, bool bedOnly = false)
        {
            reserved = null;
            point = default;
            place = null;
            available = alreadyDone = false;
            const float reach = 1.85f;
            Actor nearestAvailable = null, nearestUsed = null;
            float availableDistance = reach, usedDistance = reach;
            foreach (var actor in actors)
            {
                var p = actor.Place;
                bool playerPatient = actor.Visit?.PlayerClinicalCase != null &&
                    (actor.Visit.PlayerClinicalCase.Status == PlayerClinicalStatus.Called ||
                     actor.Visit.PlayerClinicalCase.Status == PlayerClinicalStatus.Exam ||
                     actor.Visit.PlayerClinicalCase.Status == PlayerClinicalStatus.Following ||
                     actor.Visit.PlayerClinicalCase.Status == PlayerClinicalStatus.Ward);
                if (InNursingCare(actor) || (actor.Visit?.Stage!=VisitStage.Care && !(playerPatient && actor.Visit.Stage==VisitStage.Consulting)) ||
                    actor.Returning!=null || actor.Phase != Phase.Occupied || p.Role != "Patient" || (p.IsBed && !actor.BedAligned) ||
                    !actor.Ped.Exists() || actor.Ped.IsDead || (bedOnly && !p.IsBed)) continue;
                if(sample=="Imaging" && (actor.Ped.IsRagdoll || actor.Ped.IsInVehicle() ||
                    actor.Ped.Position.DistanceTo(player)>2.5f)) continue;
                bool used = sample=="Imaging" ? false : sample == null ? actor.Evaluated : sample == "Temperatura" ? actor.TemperatureTaken :
                    sample == "Tratar" ? actor.Treated : sample == "Sangue" ? actor.BloodTaken : actor.FluidsTaken;
                if (requestedVisit != null && requestedVisit != actor.VisitId) continue;
                var access = p.IsBed ? p.Gate : new Vector3(p.Pose.X,p.Pose.Y,p.Gate.Z);
                float distance = player.DistanceTo(access);
                if (distance > reach) continue;
                if (used)
                {
                    if (distance < usedDistance) { usedDistance = distance; nearestUsed = actor; }
                }
                else if (distance < availableDistance)
                {
                    availableDistance = distance;
                    nearestAvailable = actor;
                }
            }
            var chosen = nearestAvailable ?? nearestUsed;
            if (chosen == null) return null;
            var chosenPlace = chosen.Place;
            point = chosenPlace.IsBed ? chosenPlace.Gate : new Vector3(chosenPlace.Pose.X,chosenPlace.Pose.Y,chosenPlace.Gate.Z);
            place = chosenPlace.Id;
            available = nearestAvailable != null;
            alreadyDone = nearestAvailable == null;
            reserved = chosen;
            return chosen.VisitId;
        }

        internal bool CompletePatientAction(string visit, string sample)
        {
            var actor=actors.FirstOrDefault(a=>visit!=null && a.VisitId==visit &&
                (a.Visit.Stage==VisitStage.Care || a.Visit.PlayerClinicalCase?.Status==PlayerClinicalStatus.Called) && a.Phase==Phase.Occupied &&
                a.Ped.Exists() && !a.Ped.IsDead);
            if(actor==null) return false;
            if (sample == null) actor.Evaluated = true;
            else if (sample == "Temperatura") actor.TemperatureTaken = true;
            else if (sample == "Tratar") actor.Treated = true;
            else if (sample == "Sangue") { actor.Visit.BloodTaken = actor.BloodTaken = true; visits.Save(); }
            else actor.FluidsTaken = true;
            return true;
        }

        internal void SetShift(Staff staff, DateTime time)
        {
            if (!posts.Change(staff,time)) return;
            var start = shift;
            if (staff == null)
            {
                foreach (var actor in actors.Where(a => a.Employee != null).ToArray())
                    Release(actor, Game.GameTime, 0);
            }
            else
            {
                log("Eclipse " + start.ToString("s") + " " + string.Join(", ", team.Select(m => m.Occurrence(start) + " " + m.Name)));
                foreach (var member in team)
                    if (!health.Available(member.Uniform)) log("Eclipse missing uniform " + member.Uniform.FileKey);
            }
        }
        private int last, lastReport;
        private static readonly Vector3 Center = new Vector3(-676,330,87);
        // Exterior sidewalk points from the validated Eclipse route matrix.
        private static readonly Vector3[] Street = {
            new Vector3(-671.423f,311.772f,82.084f),
            new Vector3(-689.006f,314.656f,82.101f), new Vector3(-664.292f,312.811f,82.085f),
            new Vector3(-700.809f,317.5f,82.092f), new Vector3(-654.956f,314.146f,82.084f)
        };
        private static readonly Vector3 MainDoor = new Vector3(-681.366f,312.385f,82.086f);
        private int interior, nextEntry;
        private bool initialized;
        private bool populationCleared;

        public HospitalPopulation(Action<string> log, IHealthSettings health, string directory)
        {
            this.health = health;
            this.log = log;
            using (var reader = new StreamReader(typeof(HospitalPopulation).Assembly.GetManifestResourceStream("Eclipse.tsv")))
            {
                string line;
                while ((line = reader.ReadLine()) != null) places.Add(new Place(line));
            }
            // Standing posts on the second floor, independent of bed and visitor reservations.
            void Post(string role, float x, float y)
            {
                string id = role + "-" + places.Count;
                places.Add(new Place(FormattableString.Invariant($"{id}\tStaff\tTalk\t{role}\t{x}\t{y}\t87.019\t175\t{x}\t{y}\t{x}\t{y}\t87.019")));
            }
            Post("Nurse",-665.31f,317.744f);
            Post("Nurse",-671.041f,316.973f);
            Post("Nurse",-675.62f,317.408f);
            Post("Nurse",-679.949f,318.89f);
            Post("Nurse",-668.869f,317.796f);
            Post("Surgeon",-662.397f,318.534f);
            Post("Surgeon",-658.883f,317.399f);
            Post("Surgeon",-655.77f,318.172f);
            AddClinicStandingPlaces();
            visits = VisitBook.OpenHospital(directory,AnchorKind,patientModels,log);
        }

        private void AddClinicStandingPlaces()
        {
            // These positions use the open strip between the reception chairs and front desk.
            const float y=325.245f, z=82.083f;
            for(int index=0;index<5;index++)
            {
                float x=-670.55f-index*1.3f;
                var pose=new Vector3(x,y,z);
                var start=new Vector3(x-.272f,y+1.014f,z);
                string[] fields={"ClinicStanding-"+(index+1),"Reception","Talk","Patient",
                    pose.X.ToString(CultureInfo.InvariantCulture),pose.Y.ToString(CultureInfo.InvariantCulture),
                    pose.Z.ToString(CultureInfo.InvariantCulture),"90",
                    pose.X.ToString(CultureInfo.InvariantCulture),pose.Y.ToString(CultureInfo.InvariantCulture),
                    start.X.ToString(CultureInfo.InvariantCulture),start.Y.ToString(CultureInfo.InvariantCulture),
                    start.Z.ToString(CultureInfo.InvariantCulture)};
                places.Add(new Place(string.Join("\t",fields)));
            }
        }

        private bool Ready()
        {
            if (interior == 0)
            {
                interior = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS,-672.46f,325.24f,82.6f);
                if (interior == 0) return false;
                Function.Call(Hash.PIN_INTERIOR_IN_MEMORY,interior);
            }
            return Function.Call<bool>(Hash.IS_INTERIOR_READY,interior);
        }

        private bool InsideHospital(Ped ped)
        {
            int roomInterior = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, ped.Handle);
            if (roomInterior != 0) return roomInterior == interior;

            // Released peds can lose their interior association while seated below the floor.
            var position = ped.Position;
            if (position.DistanceTo(Center) > 85f) return false;
            if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, position.X, position.Y, position.Z) == interior)
                return true;
            return places.Any(p => position.DistanceTo2D(p.Pose) < .65f &&
                Math.Abs(position.Z - p.Gate.Z) < 1.6f);
        }

        private bool ClearPreviousPopulation()
        {
            if (populationCleared) return true;
            var player = Game.Player.Character;
            if (interior == 0 || player == null || !player.Exists()) return false;

            int removed = 0;
            int remaining = 0;
            foreach (var ped in World.GetAllPeds())
            {
                if (ped == null || !ped.Exists() || ped.Handle == player.Handle ||
                    Function.Call<bool>(Hash.IS_PED_A_PLAYER, ped.Handle) || !InsideHospital(ped)) continue;

                int handle = ped.Handle;
                Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, handle, true, true);
                ped.Delete();
                if (Function.Call<bool>(Hash.DOES_ENTITY_EXIST, handle)) remaining++;
                else removed++;
            }
            log("Eclipse population cleanup removed=" + removed + " remaining=" + remaining);
            populationCleared = remaining == 0;
            return populationCleared;
        }

        // Invoked only by the initial startup transition, before the camera returns.
        public bool PrepareArrival(CharacterLocation destination, bool dark)
        {
            try
            {
                var player = new Vector3(destination.X,destination.Y,destination.Z);
                if (initialized || player.DistanceTo(Center)>160 || player.Z>130 ||
                    !Function.Call<bool>(Hash.IS_MODEL_IN_CDIMAGE,new Model("shmann_ehos_chair04").Hash)) return true;
                if (!Ready() || !dark || !ClearPreviousPopulation()) return false;
                int now = Game.GameTime;
                while (actors.Count < Capacity)
                {
                    int count = actors.Count;
                    Reserve(player,now,initial:true);
                    if (count == actors.Count) break;
                }
                foreach (var actor in actors.ToArray())
                {
                    if (actor.Phase != Phase.Loading) continue;
                    try
                    {
                        if (!Advance(actor,now,true)) Release(actor,now,5000);
                    }
                    catch (Exception e)
                    {
                        log("Eclipse initial " + actor.Place.Id + " " + e.Message);
                        Evacuate(actor,now);
                    }
                }
                if (actors.Any(a => a.Phase == Phase.Loading)) return false;
                initialized = true;
                log("Eclipse initial occupancy " + actors.Count);
                return true;
            }
            catch (Exception e)
            {
                log("Eclipse initial population skipped " + e.Message);
                return true;
            }
        }

        public void Update(bool startupFinished)
        {
            try
            {
                int now = Game.GameTime;
                foreach(var actor in actors)
                    if(actor.Returning!=null && actor.Returning(now)) actor.Returning=null;
                if (now - last < 250) return;
                last = now;
                var character = Game.Player.Character;
                if (character == null || !character.Exists()) return;
                var player = character.Position;
                if (player.DistanceTo(Center) > 245)
                {
                    if (interior != 0 || actors.Count != 0) Clear();
                    return;
                }
                if (!Function.Call<bool>(Hash.IS_MODEL_IN_CDIMAGE,new Model("shmann_ehos_chair04").Hash) ||
                    !Ready())
                {
                    if (initialized) Clear();
                    return;
                }
                if (!initialized && !startupFinished)
                {
                    // Reserve and stream during startup. Only PrepareArrival may place actors indoors.
                    if (actors.Count < Capacity) Reserve(player,now);
                    foreach (var actor in actors.Where(a => a.Phase == Phase.Loading))
                    {
                        actor.Since = now;
                        actor.Model.Request();
                        if (actor.Dictionary != null) Function.Call(Hash.REQUEST_ANIM_DICT,actor.Dictionary);
                    }
                    return;
                }
                if (!ClearPreviousPopulation()) return;
                initialized = true;

                for (int i = actors.Count-1; i >= 0; i--)
                {
                    var actor = actors[i];
                    try
                    {
                        if (!Advance(actor, now)) Release(actor, now, 5000);
                    }
                    catch (Exception error)
                    {
                        log("Eclipse " + actor.Place.Id + " " + actor.Phase + ": " + error.Message);
                        Evacuate(actor,now);
                    }
                }
                UpdateAdmissions(now);
                UpdateNurseExam(now);
                Reserve(player, now);
                if (now - lastReport >= 15000)
                {
                    lastReport = now;
                    log("Eclipse 1.6 visits=" + ActiveVisits + " limit=" + PatientLimit + " actors=" + actors.Count + " occupied=" +
                        string.Join(", ", actors.Where(a => a.Phase == Phase.Occupied).Select(a => a.Place.Id)));
                }
            }
            catch (Exception error)
            {
                log("Eclipse: " + error.Message);
            }
        }

        private void Reserve(Vector3 player, int now, bool initial = false)
        {
            if (actors.Count >= Capacity || health.Owner == null) return;
            var remaining = new Dictionary<string,int> {
                ["Patient"] = 0, ["Visitor"] = VisitorLimit,
                ["Doctor"] = 0, ["Receptionist"] = 0, ["Nurse"] = 0, ["Surgeon"] = 0
            };
            foreach (var member in team)
                if (health.Available(member.Uniform)) remaining[member.Role.ToString()]++;
            foreach (var actorInUse in actors) remaining[actorInUse.Place.Role]--;
            int doctors=actors.Count(a=>a.Place.Zone=="Doctor");
            var candidate = places.Where(p => remaining[p.Role] > 0 && !visits.Taken(p.Id) && !NursingStation(p)
                && ClinicSeating.CanAssign(p.Id,p.Zone,PlayerSeat,doctors) && p.Id!=Workstation.Xray.Id
                && now >= p.Retry && player.DistanceTo(p.Start) > 2 && player.DistanceTo(p.Pose) > 1
                && !actors.Any(a => a.Place == p || (!initial && a.Phase != Phase.Occupied &&
                    (a.Place.Start.DistanceTo(p.Start) < .8f || a.Place.Gate.DistanceTo(p.Gate) < .7f))))
                .OrderBy(p => p.Zone=="FrontDesk" ? 0 : 1)
                .ThenBy(p => actors.Count(a => a.Place.Zone == p.Zone && a.Place.Role == p.Role) / (double)Quota(p.Zone))
                .ThenBy(p => random.Next()).FirstOrDefault();
            if (candidate == null) return;
            var employee = posts.Available(candidate.Role, health.Available);
            if (employee == null && candidate.Role != "Visitor") return;
            var uniform = employee == null ? null : health.Uniform(employee.Uniform);
            if (employee != null && (uniform == null || uniform.Female != employee.Female)) return;
            var modelName = uniform != null ? (uniform.Female ? "mp_f_freemode_01" : "mp_m_freemode_01") :
                visitorModels[random.Next(visitorModels.Length)];
            var actor = new Actor { Place = candidate, Since = now, Duration = random.Next(65000,155000),
                Model = new Model(modelName), Uniform = uniform, Employee = employee, Shift = shift };
            if (candidate.IsBed) SetBedAnimation(actor);
            if (candidate.Scene == "Talk")
            {
                actor.Dictionary = uniform?.Female == true || modelName.StartsWith("a_f_",StringComparison.Ordinal)
                    ? "amb@world_human_hang_out_street@female_arms_crossed@idle_a"
                    : "amb@world_human_hang_out_street@male_b@idle_a";
                actor.Clip = random.Next(2)==0 ? "idle_a" : "idle_b";
            }
            if (employee != null) posts.Take(candidate.Id,employee);
            actors.Add(actor);
        }

        private static int Quota(string zone)
        {
            switch (zone)
            {
                case "Reception": return 10;
                case "Room": return 7;
                case "Waiting": return 5;
                case "FrontDesk":
                case "Recovery":
                case "Ward": return 3;
                case "Office": return 3;
                default: return 2;
            }
        }

        private static void Walk(Ped ped, Vector3 target)
        {
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped.Handle, target.X,target.Y,target.Z,
                1f, 180000, .22f, 0, 0f);
        }

        private bool StreetEntry(int now, out Vector3 spawn)
        {
            spawn = default;
            if (now < nextEntry) return false;
            var player = Game.Player.Character.Position;
            int start = random.Next(Street.Length);
            for (int i=0; i<Street.Length; i++)
            {
                var point = Street[(start+i)%Street.Length];
                if (player.DistanceTo(point)<12 ||
                    Function.Call<bool>(Hash.IS_SPHERE_VISIBLE,point.X,point.Y,point.Z+1f,1.6f) ||
                    Function.Call<bool>(Hash.IS_ANY_PED_NEAR_POINT,point.X,point.Y,point.Z+.9f,1.6f)) continue;
                spawn = point;
                nextEntry = now+1500;
                return true;
            }
            nextEntry = now+500;
            return false;
        }

        private static bool PlaceTaken(Place place, Ped arriving = null)
        {
            // A previous occupant may still be here after a script reload.
            // Check the whole seat column, including peds stuck below the cushion.
            foreach (var other in World.GetNearbyPeds(place.Pose, 1.6f))
            {
                if (!other.Exists() || (arriving != null && other.Handle == arriving.Handle)) continue;
                var position = other.Position;
                if (position.DistanceTo2D(place.Pose) < .55f && Math.Abs(position.Z - place.Pose.Z) < 1.4f)
                    return true;
            }
            return false;
        }

        private bool Advance(Actor a, int now, bool initial = false)
        {
            int age = now - a.Since;
            var p = a.Place;
            if (a.Employee != null && a.Shift != shift && a.Phase != Phase.Leaving)
            {
                if (a.Ped == null || !a.Ped.Exists()) return false;
                BeginExit(a,now);
                return true;
            }
            if (a.Phase == Phase.Loading)
            {
                if (age > 10000 || !a.Model.IsValid || !a.Model.IsPed)
                    throw new InvalidOperationException("Unavailable model or animation " + a.Model.Hash + " " + a.Dictionary);
                a.Model.Request();
                if (a.Dictionary != null) Function.Call(Hash.REQUEST_ANIM_DICT, a.Dictionary);
                if (!a.Model.IsLoaded || (a.Dictionary != null && !Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED,a.Dictionary)))
                    return true;
                Vector3 spawn;
                if (initial && a.Visit?.Stage!=VisitStage.Leaving)
                {
                    if (!Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT)) return true;
                    spawn = p.Pose;
                    if ((p.Scene == "Seat" || p.IsBed) ? PlaceTaken(p) :
                        Function.Call<bool>(Hash.IS_ANY_PED_NEAR_POINT,spawn.X,spawn.Y,p.Gate.Z+.85f,.55f))
                        return false;
                }
                else if (a.Visit!=null && a.Visit.Stage!=VisitStage.Entry)
                {
                    spawn = p.Start;
                    if (Function.Call<bool>(Hash.IS_ANY_PED_NEAR_POINT,spawn.X,spawn.Y,spawn.Z+.9f,.45f))
                        spawn=p.Gate;
                    if (Function.Call<bool>(Hash.IS_ANY_PED_NEAR_POINT,spawn.X,spawn.Y,spawn.Z+.9f,.45f))
                    {
                        a.Since=now;
                        return true;
                    }
                }
                else if (!StreetEntry(now,out spawn))
                {
                    a.Since = now;
                    return true;
                }
                a.Exit = MainDoor;
                if (initial) spawn.Z = p.Gate.Z;
                a.Ped = World.CreatePed(a.Model,spawn + Vector3.WorldUp,p.Heading);
                if (a.Ped == null || !a.Ped.Exists()) throw new InvalidOperationException("Spawn failed");
                a.Ped.IsPersistent = true;
                // Use the catalogued sleeveless outfit, not a randomized torso variant.
                if (p.Role == "Patient")
                    Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION,a.Ped.Handle);
                if (a.Uniform != null)
                {
                    int handle = a.Ped.Handle;
                    bool female = a.Employee.Female;
                    if (!staffHair.TryGetValue(female, out var cuts))
                    {
                        cuts = NativeCharacterAppearance.GetValidHairDrawables(handle, female, log)
                            .Where(cut => cut > 0 && Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, handle, 2, cut, 0))
                            .ToArray();
                        if (cuts.Length > 0) staffHair[female] = cuts;
                        else log("Eclipse: no hair available for " + a.Model.Hash);
                    }
                    a.Employee.Style(a.Uniform, cuts, Function.Call<int>(Hash.GET_NUM_PED_HAIR_TINTS),
                        female ? 0 : Function.Call<int>(Hash.GET_PED_HEAD_OVERLAY_NUM, 1));
                    NativeCharacterAppearance.Apply(handle, a.Uniform);
                }
                a.Ped.BlockPermanentEvents = true;
                if (initial)
                {
                    Occupy(a,now,true);
                    return true;
                }
                if (a.Visit!=null)
                {
                    Route(a,now);
                    return true;
                }
                log("Eclipse street entry " + p.Id + " " + spawn);
                Walk(a.Ped,p.Gate);
                a.Phase = Phase.Arriving;
                a.Since = now;
                return true;
            }
            var ped = a.Ped;
            if (ped==null || !ped.Exists() || ped.IsDead) return false;
            if (jobs.Any(j=>j.Nurse==a || j.Patient==a)) return true;
            if (a.Visit!=null) return TickVisit(a,now);
            var pos = ped.Position;
            if (a.Phase != Phase.Occupied)
            {
                bool leaving = a.Phase == Phase.Leaving;
                var goal = leaving ? a.Exit : p.Gate;
                if (!leaving && p.IsBed && pos.DistanceTo2D(goal)<.48f &&
                    Math.Abs(pos.Z-goal.Z)<=1.5 && InView(ped,p.Pose))
                {
                    a.Since = now;
                    return true;
                }
                if (age > 175000)
                {
                    if (++a.WalkRetries > 2)
                    {
                        if (leaving && a.Employee != null) return false;
                        if (leaving) a.WalkRetries = 0;
                        else
                        {
                            log("Eclipse arrival timeout " + p.Id);
                            a.Phase = Phase.Leaving;
                            a.Exit = MainDoor;
                            a.WalkRetries = 0;
                        }
                    }
                    if (leaving) a.Exit = Street[random.Next(Street.Length)];
                    Walk(ped,a.Phase == Phase.Leaving ? a.Exit : p.Gate);
                    a.Since = now;
                    return true;
                }
                if (Math.Abs(pos.Z-goal.Z)>1.5 || pos.DistanceTo2D(goal)>(leaving ? 1.2f : .48f)) return true;
                if (leaving) return false;
                if ((p.Scene == "Seat" || p.IsBed) && PlaceTaken(p,ped))
                {
                    log("Eclipse place already occupied " + p.Id);
                    BeginExit(a,now);
                    return true;
                }
                Occupy(a,now,false);
                return true;
            }
            if (a == reserved || a.Returning!=null) return true;
            AlignBed(a,now);
            if (p.IsBed && !a.BedAligned && age > 6000)
            {
                log("Eclipse bed alignment timeout " + p.Id);
                BeginExit(a,now);
                return true;
            }
            if (age > 6000 && (pos.DistanceTo2D(p.Pose)>1f || (a.Dictionary != null
                ? !Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM,ped.Handle,a.Dictionary,a.Clip,3)
                : !Function.Call<bool>(Hash.IS_PED_USING_ANY_SCENARIO,ped.Handle))))
            {
                if (p.IsBed && InView(ped,p.Gate)) return true;
                log("Eclipse interrupted " + p.Id);
            }
            else if (a == reserved || a.Employee != null || age < a.Duration) return true;
            if (p.IsBed)
            {
                var gate = p.Gate + Vector3.WorldUp;
                if (InView(ped,p.Gate) || World.GetNearbyPeds(gate,.7f).Any(other => other.Handle != ped.Handle))
                    return true;
                // Resume navigation off the mattress, only while both points are hidden.
                Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY,ped.Handle);
                Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,ped.Handle,gate.X,gate.Y,gate.Z,false,false,false);
            }
            BeginExit(a,now);
            return true;
        }

        private static Vector3 OnFloor(Vector3 point)
        {
            using (var ground = new OutputArgument())
            {
                if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD,point.X,point.Y,point.Z+3f,
                    ground,false,false))
                {
                    float z=ground.GetResult<float>();
                    if (!float.IsNaN(z) && !float.IsInfinity(z) && Math.Abs(z-point.Z)<1f)
                        return new Vector3(point.X,point.Y,z);
                }
            }
            return point;
        }

        private static bool InView(Ped ped,Vector3 point) =>
            Function.Call<bool>(Hash.IS_ENTITY_ON_SCREEN,ped.Handle) ||
            Function.Call<bool>(Hash.IS_SPHERE_VISIBLE,point.X,point.Y,point.Z+.6f,1f);

        internal const string LyingDictionary="anim@gangops@morgue@table@";
        private static string BedDictionary(Place place) => place.Scene=="RaisedBed"
            ? "anim@amb@business@bgen@bgen_no_work@" : LyingDictionary;

        private static void SetBedAnimation(Actor actor)
        {
            bool seated = actor.Place.Scene == "RaisedBed";
            actor.Dictionary = BedDictionary(actor.Place);
            actor.Clip = seated ? "sit_phone_phoneputdown_idle_nowork" : "body_search";
        }

        private static void AlignBed(Actor actor, int now)
        {
            if (!actor.Place.IsBed || actor.BedAligned || now - actor.Since < 500) return;
            var ped = actor.Ped;
            if (!Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM,ped.Handle,actor.Dictionary,actor.Clip,3)) return;
            var pelvis = Function.Call<Vector3>(Hash.GET_PED_BONE_COORDS,ped.Handle,0x2E28,0f,0f,0f);
            if (actor.Place.Scene == "Bed")
            {
                var head = Function.Call<Vector3>(Hash.GET_PED_BONE_COORDS,ped.Handle,0x796E,0f,0f,0f);
                var axis = head - pelvis;
                if (axis.LengthSquared() < .01f) return;
                double headHeading = Math.Atan2(-axis.X,axis.Y)*180/Math.PI;
                float correction = (float)((actor.Place.Heading + 180 - headHeading + 540)%360 - 180);
                if (Math.Abs(correction) > 3)
                {
                    ped.Heading += correction;
                    return; // Sample the bones again after the rotation has taken effect.
                }
            }
            var root = ped.Position + (actor.Place.Pose - pelvis);
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,ped.Handle,root.X,root.Y,root.Z,true,true,true);
            Function.Call(Hash.RESET_ENTITY_ALPHA,ped.Handle);
            actor.BedAligned = true;
        }

        private static void Occupy(Actor a,int now,bool initial)
        {
            var p = a.Place;
            var ped = a.Ped;
            Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY,ped.Handle);
            var v = p.Pose;
            if (p.Scene=="Talk" && a.Dictionary==null)
                Function.Call(Hash.TASK_STAND_STILL,ped.Handle,-1);
            else if (a.Dictionary != null)
            {
                if (p.IsBed) Function.Call(Hash.SET_ENTITY_ALPHA,ped.Handle,0,false);
                else if (p.Scene == "Talk")
                {
                    v=OnFloor(v);
                    Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,ped.Handle,v.X,v.Y,v.Z,false,false,false);
                }
                ped.Heading = p.Heading;
                ped.IsPositionFrozen = p.IsBed;
                Function.Call(Hash.TASK_PLAY_ANIM,ped.Handle,a.Dictionary,a.Clip,4f,-4f,-1,1,0f,false,false,false);
            }
            else
            {
                if (p.Zone == "Reception" || p.Zone == "Waiting") v.Z += .035f;
                Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION,ped.Handle,
                    p.Scene == "Eat" ? "PROP_HUMAN_SEAT_CHAIR_FOOD" : "PROP_HUMAN_SEAT_CHAIR",
                    v.X,v.Y,v.Z,p.Heading,-1,true,!initial);
            }
            a.Phase = Phase.Occupied;
            a.Since = now;
        }

        private static void BeginExit(Actor a,int now)
        {
            var ped = a.Ped;
            var p = a.Place;
            if (p.IsBed) Function.Call(Hash.RESET_ENTITY_ALPHA,ped.Handle);
            ped.IsPositionFrozen = false;
            Function.Call(Hash.CLEAR_PED_TASKS,ped.Handle);
            Walk(ped,a.Exit);
            a.WalkRetries = 0;
            a.Phase = Phase.Leaving;
            a.Since = now;
        }

        private void Evacuate(Actor actor,int now)
        {
            if (actor.Visit!=null)
            {
                if (actor.Phase==Phase.Loading && actor.Ped==null && actor.Visit.Stage==VisitStage.Entry)
                {
                    // Keep the visit and try a different local model after a streaming failure.
                    var options=patientModels.Where(m=>m!=actor.Visit.Model).ToArray();
                    var old=actor.Visit.Model;
                    actor.Visit.Model=options[random.Next(options.Length)];
                    if (!visits.Save()) actor.Visit.Model=old;
                }
                Suspend(actor,now);
                return;
            }
            var ped=actor.Ped;
            if (ped==null || !ped.Exists() || ped.IsDead)
            {
                Release(actor,now,30000);
                return;
            }
            if (actor.Place.IsBed) Function.Call(Hash.RESET_ENTITY_ALPHA,ped.Handle);
            ped.IsPositionFrozen = false;
            actor.Exit=MainDoor;
            actor.Phase=Phase.Leaving;
            actor.Since=now;
            actor.WalkRetries=0;
            Function.Call(Hash.CLEAR_PED_TASKS,ped.Handle);
            Walk(ped,MainDoor);
        }

        private void Release(Actor actor, int now, int delay)
        {
            if (actor.Visit!=null) { Suspend(actor,now); return; }
            if (actor.Place.Role=="Visitor" && actor.Phase == Phase.Leaving && actor.Ped != null && actor.Ped.Exists() &&
                !actor.Ped.IsDead && actor.Ped.Position.DistanceTo2D(MainDoor) > 1.5f)
            {
                Evacuate(actor,now);
                return;
            }
            actors.Remove(actor);
            if (actor == reserved) ReleasePatient();
            posts.Release(actor.Place.Id);
            actor.Place.Retry = now + delay;
            try
            {
                var ped = actor.Ped;
                if (ped != null && ped.Exists())
                {
                    ped.IsPositionFrozen = false;
                    if (actor.Place.IsBed) Function.Call(Hash.RESET_ENTITY_ALPHA,ped.Handle);
                    ped.BlockPermanentEvents = false;
                    if (!ped.IsDead)
                    {
                        ped.KeepTaskWhenMarkedAsNoLongerNeeded = true;
                        Function.Call(Hash.TASK_WANDER_STANDARD,ped.Handle,ped.Heading,10);
                    }
                    ped.MarkAsNoLongerNeeded();
                    if (actor.Phase == Phase.Leaving && delay == 5000)
                        log("Eclipse street handoff " + actor.Place.Id);
                }
            }
            catch (Exception e) { log("Eclipse cleanup " + e.Message); }
            try
            {
                if (!actors.Any(a => a.Model.Hash == actor.Model.Hash)) actor.Model.MarkAsNoLongerNeeded();
                if (actor.Dictionary != null && !actors.Any(a => a.Dictionary == actor.Dictionary))
                    Function.Call(Hash.REMOVE_ANIM_DICT, actor.Dictionary);
            }
            catch (Exception e) { log("Eclipse streaming cleanup " + e.Message); }
        }

        internal void SaveVisits()
        {
            if (visits.Active.Count>0) visits.Save();
        }

        public void Clear()
        {
            jobs.Clear();
            SaveVisits();
            foreach (var actor in actors.ToArray())
            {
                try
                {
                    if (actor.Visit!=null) { Suspend(actor,Game.GameTime); continue; }
                    var ped=actor.Ped;
                    if (ped==null || !ped.Exists()) continue;
                    ped.IsPositionFrozen=false;
                    if (actor.Place.IsBed) Function.Call(Hash.RESET_ENTITY_ALPHA,ped.Handle);
                    ped.BlockPermanentEvents=false;
                    ped.KeepTaskWhenMarkedAsNoLongerNeeded=true;
                    if (!ped.IsDead && ped.Position.DistanceTo2D(MainDoor)>1.5f)
                    {
                        Function.Call(Hash.CLEAR_PED_TASKS,ped.Handle);
                        Walk(ped,MainDoor);
                    }
                    else if (!ped.IsDead)
                        Function.Call(Hash.TASK_WANDER_STANDARD,ped.Handle,ped.Heading,10);
                    ped.MarkAsNoLongerNeeded();
                }
                catch (Exception e) { log("Eclipse unload " + actor.Place.Id + " " + e.Message); }
            }
            ReleasePatient();
            actors.Clear();
            posts.Clear();
            try { if (interior != 0) Function.Call(Hash.UNPIN_INTERIOR,interior); }
            catch (Exception e) { log("Eclipse interior cleanup " + e.Message); }
            interior=0;
            initialized=false;
            populationCleared=false;
        }
    }
}
