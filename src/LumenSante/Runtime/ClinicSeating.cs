namespace LumenSante.Runtime
{
    internal static class ClinicSeating
    {
        internal static bool Includes(string zone) =>
            zone=="Doctor" || zone=="Office" || zone=="Clinic" || zone=="ClinicDesk";

        internal static bool CanAssign(string id,string zone,string playerSeat,int doctors) =>
            id!=playerSeat && (zone!="Doctor" || doctors<2);
    }
}
