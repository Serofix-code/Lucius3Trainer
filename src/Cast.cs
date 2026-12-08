using System.Collections.Generic;
using System.Linq;

namespace Lucius3Trainer
{
    // Who is in which of the scenes that start when you walk somewhere. The game only puts most people in town
    // when such a scene runs, and opening every scene to find out would take too long while you play.
    internal static class Cast
    {
        static readonly Dictionary<string, string[]> Scenes = new[]
        {
            "001_BusScene:Gabriel",
            "003_First_Obstacle:McGuffin",
            "004_Second_Obstacle:McGuffin",
            "005_Third_Obstacle:McGuffin",
            "006_BeforeFourthObstacle:McGuffin",
            "007_FourthObstacle_B:McGuffin",
            "008_TitleSequence:McGuffin",
            "009_McGuffinCatchesUp:McGuffin",
            "010_EnterTheBarbequeB:LouisGreen,LtKimble",
            "011_MeetingNancy:DaveFreeman,DerekMorgan,JamieFreeman,NancyMorgan,SamanthaMorgan,WilliamFreeman",
            "013_OverhearTheMayor:Gabriel,Judge,Mayor",
            "017_MeetingTheKidsA:DaveFreeman,DerekMorgan,JamieFreeman,SamanthaMorgan,WilliamFreeman",
            "017_MeetingTheKidsB:DaveFreeman,DerekMorgan,JamieFreeman,SamanthaMorgan,WilliamFreeman",
            "019_LeavingTheParty:LouisGreen,McGuffin",
            "020_ComingToHome:McGuffin",
            "023_Chapter1Begins:McGuffin",
            "024A_WeLeaveHome_A:McGuffin",
            "024B_WeLeaveHome_B:McGuffin",
            "024C_WeLeaveHome_C:McGuffin",
            "025_FirstFreemanVisit:DaveFreeman,GaryFreeman,JamieFreeman,LinneaFreeman,McGuffin,WilliamFreeman",
            "026_FreemanKids2:DaveFreeman,JamieFreeman,WilliamFreeman",
            "027A_FreemansOfficeA:GaryFreeman,McGuffin",
            "027B_FreemansOfficeB:GaryFreeman",
            "028_FirstSchoolVisit:AmandaGreen,McGuffin",
            "031_FirstMotelVisit:BanterMason,McGuffin,PaulaLambert",
            "035_AlmostCaught:BanterMason",
            "036_FirstVisitToMorgans:DerekMorgan,JamesMorgan,SamanthaMorgan",
            "037_FirstJunkyardVisitA:Ceefor",
            "037_FirstJunkyardVisitB:Ceefor",
            "038_FirstHarbourVisitA:LarryFerguson,McGuffin",
            "039_FirstGabrielVisitA:McGuffin",
            "039_FirstGabrielVisitSetup:McGuffin",
            "040_FirstStoreMoveEnemies:NancyMorgan",
            "040_FirstStoreVisit:Ceefor,McGuffin,NancyMorgan",
            "041A_FirstGasStationVisit:McGuffin",
            "041B_FirstGasStationVisitB:McGuffin",
            "041C_FirstGasStationVisitC:BruceWilliams,McGuffin",
            "041_GasStationMoveEnemies:BruceWilliams",
            "042_FirstTownHall:McGuffin",
            "043_Office:LouisGreen,Mayor,McGuffin",
            "045_FirstDinerVisit:CherylWilliams,LouisGreen,RobertWilliams",
            "046B_MayorReturns:Mayor",
            "048_RevealingTheHorsesB:McGuffin",
            "051_WhoIsTheSecondHorseman:McGuffin",
            "052_TheTrial:AmandaGreen,Ceefor,Gabriel,GaryFreeman,JamesMorgan,Judge,LinneaFreeman,LtKimble,McGuffin,NancyMorgan,PreacherCooper",
            "052_TheTrialEndMoveEnemies:Gabriel,Judge,LtKimble,McGuffin",
            "052_TheTrialMoveEnemies:AmandaGreen,Gabriel,GaryFreeman,JamesMorgan,LinneaFreeman,LtKimble,McGuffin,NancyMorgan,PreacherCooper",
            "053_DinerMoveEnemies:CherylWilliams,LinneaFreeman",
            "053_DinerMoveEnemiesB:CherylWilliams,RobertWilliams",
            "053_SecondDinerVisit:CherylWilliams,LinneaFreeman",
            "054_MovingTheCurtainA:BanterMason",
            "056_ChurchDoorA:AmandaGreen,BanterMason,BruceWilliams,CherylWilliams,GaryFreeman,JamesMorgan,LinneaFreeman,LouisGreen,NancyMorgan,PreacherCooper,RobertWilliams",
            "057_SecondJunkyardTripA:Ceefor",
            "057_SecondJunkyardTripB:Ceefor",
            "060_GatheringTheCommunionB:McGuffin,PreacherCooper",
            "060_GatheringTheCommunionC:AmandaGreen,BanterMason,BruceWilliams,CherylWilliams,GaryFreeman,JamesMorgan,LinneaFreeman,LouisGreen,NancyMorgan,PreacherCooper,RobertWilliams",
            "060_GatheringTheCommunionD:AmandaGreen,BanterMason,BruceWilliams,CherylWilliams,GaryFreeman,JamesMorgan,LinneaFreeman,LouisGreen,NancyMorgan,PreacherCooper,RobertWilliams",
            "061_CommunionHasEnded:AmandaGreen,BanterMason,BruceWilliams,CherylWilliams,GaryFreeman,JamesMorgan,LinneaFreeman,LouisGreen,McGuffin,NancyMorgan,PreacherCooper,RobertWilliams",
            "066_MorningAfter:McGuffin",
            "067_McGuffinCoveringUpA:LtKimble,McGuffin",
            "067_McGuffinCoveringUpB:LtKimble,McGuffin",
            "068_FirstLatinHintA:McGuffin",
            "069_SecondLatinHintA:AmandaGreen",
            "069_SecondLatinHintB:AmandaGreen",
            "071_BantersDate:BanterMason,PaulaLambert",
            "071_BantersDateSetup:BanterMason,PaulaLambert",
            "073_TheSecretDoorOpensB:Judge",
            "078_Chapter4Begins:McGuffin",
            "079_CopsSuspectBanterA:LtKimble,McGuffin",
            "079_CopsSuspectBanterB:LtKimble,McGuffin",
            "081_VisitingFreemanForEvidence:LinneaFreeman,McGuffin",
            "081_VisitingFreemanForEvidenceB:McGuffin",
            "082_McGuffinMeetsTheKidsA:DaveFreeman,JamieFreeman,WilliamFreeman",
            "082_McGuffinMeetsTheKidsB:DaveFreeman,JamieFreeman,McGuffin,WilliamFreeman",
            "083_McGuffinSweatsFreemanB:LinneaFreeman,McGuffin",
            "088_BuyingThePartBruceIdle:BruceWilliams",
            "089_SupplyingThePartA:LarryFerguson",
            "090_TradingThePliersA:Ceefor",
            "092_JumpingGirlA:DerekMorgan,JamesMorgan,SamanthaMorgan",
            "092_JumpingGirlB:DerekMorgan,SamanthaMorgan",
            "097_PeekingMasonsHouseA:BanterMason,PaulaLambert",
            "104_BoatRideB:LarryFerguson",
            "104_BoatRideFergusonSetup:LarryFerguson",
            "140_HangTheMartyrs:McGuffin",
            "149_MovingTheRumble:Gabriel",
        }.ToDictionary(s => "Cutscene" + s.Split(':')[0], s => s.Split(':')[1].Split(','));

        static readonly string[] Nobody = new string[0];

        public static string[] Of(string cutscene)
        {
            string[] who;
            return cutscene != null && Scenes.TryGetValue(cutscene, out who) ? who : Nobody;
        }
    }
}
