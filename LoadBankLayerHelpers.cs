using System.Threading;
using LoadBankMeasure = NHR.NHRDCPowerModule.Interop.NHRDCPowerModuleMeasureEnum;

namespace Infintium_Service.LoadBankLayer
{
    internal static class LoadBankLayerHelpers
    {

        /// <summary>
        /// Holds the value of the connected load bank
        /// </summary>
        public static ConnectedLoadBank LoadBankInUse = 0;

        /// <summary>
        /// Enumeration describing load bank
        /// </summary>
        public enum ConnectedLoadBank
        {
            NONE = 0,
            NHR = 1,
            CHROMA = 2
        };

        /// <summary>
        /// Global load bank connection success indicator
        /// </summary>
        public static bool TryConnect;

        public static string? VoltageSet;
        public static string? CurrentSet;
        public static string? PowerSet;
        public static bool VoltageChecked;
        public static bool CurrentChecked;
        public static bool PowerChecked;
        public static bool DischargeChecked = true;
        public static bool ChargeChecked = false;

        //Global showing row for the discharge loop
        public static string? row_num = "";

        public static float TimeRemaining = 0; //Estimate of Load Profile Timing

        public static float TimeElapsed_Profiles = 0;

        public static bool isRunning = false;

        public static bool connect_status = false;

        public static bool isOn = false;

        public static bool isActive = false;

        //Stopwatch time interval counter
        public static long elapsed_time = 0;

        //Thread object for stopwatch
        public static Thread? swThread;
        public static bool isThreadRunning = false;
        //Holds the results of the Load Bank
        public static float Resistance_Result_NHR = 0;
        public static float AmpHoursCumulative_NHR = 0;
        public static float TimeElapsed_NHR = 0;
        public static float AmpHourCharge_NHR = 0;
        public static float AmpHourDischarge_NHR = 0;
        public static float AmpHoursPositive_Result_NHR = 0;
        public static float AmpHoursNegative_Result_NHR = 0;
        public static float AmpHoursPositiveCycle_Result_NHR = 0;
        public static float AmpHoursNegativeCycle_Result_NHR = 0;
        public static float AmpHours_Result_NHR = 0;

        public static int ErrorCode_NHR = 0;
        public static string ErrorMessage_NHR = "";
        public static string LoadBankError_NHR = "";
        public static bool ErrorActive_NHR = false;
        public static LoadBankMeasure[] measurements = new LoadBankMeasure[7];
    }
}