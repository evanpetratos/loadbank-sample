/// <summary>
/// Standard usings
/// </summary>
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

/// <summary>
/// Inclusion of Projects
/// </summary>
using static Infintium_Service.LoadBankLayer.LoadBankLayerHelpers;
using static Infintium_Service.LoadBankLayer.ChromaLib;
using static Infintium_Service.LoadBankLayer.NHRLib;

using Infintium_Service.CANLayer;
using static Infintium_Service.CANLayer.CANLib;

using static Infintium_Service.Models.ExcelAPI;

namespace Infintium_Service.LoadBankLayer
{
    public class LoadBankLib
    {
        /// <summary>
        /// Values-Refreshed event handler
        /// </summary>
        public static event EventHandler? LoadBankLib_ValuesRefreshed;

        //Load Bank Output Voltage
        public static float LoadBank_Voltage
        {
            get { return _LoadBank_Voltage; }
            private set { _LoadBank_Voltage = value; }
        }
        private static float _LoadBank_Voltage = 0;

        //Load Bank Output Current
        public static float LoadBank_Current
        {
            get { return _LoadBank_Current; }
            private set { _LoadBank_Current = value; }
        }
        private static float _LoadBank_Current = 0;

        //Load Bank Output Power
        public static float LoadBank_Power
        {
            get { return _LoadBank_Power; }
            private set { _LoadBank_Power = value; }
        }
        private static float _LoadBank_Power = 0;

        public LoadBankLib()
        {
            Init_ChromaTimer();
        }

        public void LoadBankLib_OnValuesRefreshed()
        {
            LoadBankLib_ValuesRefreshed?.Invoke(this, new EventArgs());
        }

        //Stopwatch for Discharge
        public static readonly Stopwatch profile_stopwatch = new();

        /// <summary>
        /// Stopwatch function called in a thread that tracks the time between intervals
        /// </summary>
        public static void HandleProfileStopwatch()
        {
            profile_stopwatch.Start();
            while (isThreadRunning)
            {
                //update elapsed_time while the isThreadRunning flag is set to true
                elapsed_time = profile_stopwatch.ElapsedMilliseconds;
            }
            profile_stopwatch.Stop();
            profile_stopwatch.Reset();
            elapsed_time = 0;
        }
        public static async void LoadBankInitCallback()
        {
            CancellationTokenSource source = new();
            CancellationToken token = source.Token;
            token.ThrowIfCancellationRequested();

            await Task.Run(() => LoadBankInitAsync(token), token);

            source.Cancel();
        }
        public static async void LoadBankUninitCallback()
        {
            CancellationTokenSource source = new();
            CancellationToken token = source.Token;
            token.ThrowIfCancellationRequested();

            await Task.Run(() => LoadBankUninitAsync(token), token);

            source.Cancel();
        }
        public static async void SetBankToStandbyCallback()
        {
            CancellationTokenSource source = new();
            CancellationToken token = source.Token;
            token.ThrowIfCancellationRequested();

            await Task.Run(() => SetBankToStandbyAsync(token), token);

            source.Cancel();
        }
        public static async void ResetAmpHoursCallback()
        {
            CancellationTokenSource source = new();
            CancellationToken token = source.Token;
            token.ThrowIfCancellationRequested();

            await Task.Run(() => ResetAmpHours(token), token);

            source.Cancel();
        }
        public static async void ClearErrorsCallback()
        {
            CancellationTokenSource source = new();
            CancellationToken token = source.Token;
            token.ThrowIfCancellationRequested();

            await Task.Run(() => ClearErrors(token), token);

            source.Cancel();
        }
        public static async void RunProfileCallback(string load_profile, string? profile_type, int loops)
        {
            CancellationTokenSource source = new();
            CancellationToken token = source.Token;
            token.ThrowIfCancellationRequested();

            await Task.Run(() => RunProfileAsync(load_profile, profile_type, loops, token), token);

            source.Cancel();
        }
        public static async void ActivateCallback()
        {
            CancellationTokenSource source = new();
            CancellationToken token = source.Token;
            token.ThrowIfCancellationRequested();

            await Task.Run(() => ActivateAsync(token), token);

            source.Cancel();
        }
        public static async void QueryErrorsCallback()
        {
            CancellationTokenSource source = new();
            CancellationToken token = source.Token;
            token.ThrowIfCancellationRequested();

            await Task.Run(() => QueryErrors(token), token);

            source.Cancel();
        }
        public static async void RunPowerTestCallback(string excel_sheet, string power)
        {
            CancellationTokenSource source = new();
            CancellationToken token = source.Token;
            token.ThrowIfCancellationRequested();

            await Task.Run(() => RunPowerTestAsync(excel_sheet, power, token), token);

            source.Cancel();
        }
        public static async void DrainBattery1CCallback()
        {
            CancellationTokenSource source = new();
            CancellationToken token = source.Token;
            token.ThrowIfCancellationRequested();

            await Task.Run(() => DrainBattery1CAsync(), token);

            source.Cancel();
        }
        private static void LoadBankInitAsync(CancellationToken cancellationToken)
        {
            ChromaInit();
            
            if (TryConnect)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return;
            }
            
            else if (!TryConnect)
            {
                NHRInit();
            }

            if (!TryConnect)
            {
                //Alert user that load bank connection was unsuccessful
                MessageBox.Show(
                    " Connection to the Load Bank could not be established. ",
                    " Error ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                
                connect_status = false;
            }
            
            cancellationToken.ThrowIfCancellationRequested();
        }

        private static void LoadBankUninitAsync(CancellationToken cancellationToken)
        {
            switch (LoadBankInUse)
            {
                case ConnectedLoadBank.NHR:
                    try
                    {
                        NHRUninit();
                    }
                    catch
                    {
                        connect_status = true;
                    }
                    break;
                case ConnectedLoadBank.CHROMA:
                    try
                    {
                        ChromaUninit();
                    }
                    catch
                    {
                        connect_status = true;
                    }
                    break;
                default:
                    break;
            }
            
            cancellationToken.ThrowIfCancellationRequested();
        }

        private static void ActivateAsync(CancellationToken cancellationToken)
        {
            switch (LoadBankInUse)
            {
                case ConnectedLoadBank.NHR:
                    ActivateNHRStatic();
                    break;
                case ConnectedLoadBank.CHROMA:
                    ActivateChromaStatic();
                    break;
                default:
                    break;
            }
            cancellationToken.ThrowIfCancellationRequested();
        }

        private static void SetBankToStandbyAsync(CancellationToken cancellationToken)
        {
            switch (LoadBankInUse)
            {
                case ConnectedLoadBank.NHR:
                    SetNHRToStandby();
                    break;
                case ConnectedLoadBank.CHROMA:
                    SetChromaToStandby();
                    break;
                default:
                    break;
            }
            cancellationToken.ThrowIfCancellationRequested();
        }

        public static void UpdateCollection(Dictionary<string, float> collection)
        {
            LoadBank_Voltage = collection["Voltage"];
            LoadBank_Current = collection["Current"];
            LoadBank_Power = collection["Power"];
        }

        /// <summary>
        /// General Test function used to run load profiles
        /// </summary>
        /// <param name="load_profile">User-specified load profile</param>
        private static void RunProfileAsync(string load_profile, string? profile_type, int loops, CancellationToken cancellationToken)
        {
            switch (LoadBankInUse)
            {
                case ConnectedLoadBank.NHR:
                    RunNHRProfile(load_profile, profile_type, loops);
                    break;
                case ConnectedLoadBank.CHROMA:
                    RunChromaProfile(load_profile, profile_type, loops);
                    break;
                default:
                    break;
            }
            cancellationToken.ThrowIfCancellationRequested();
        }

        private static void RunPowerTestAsync(string excel_sheet, string power, CancellationToken cancellationToken)
        {
            //Create plot for the test
            //use above object parameters to set axes and plot nominal criteria

            DataTable dT = CsvToDataTable.ConvertCsvToDataTable(System.IO.Path.GetFullPath(power));
            string? first_row_set_value = dT.Rows[0]["Set Value"].ToString();
            string? first_row_duration = dT.Rows[0]["Duration"].ToString();
            float set_val = 0;
            if (first_row_set_value != null)
            {
                if (first_row_set_value[..1] == "-")
                {
                    set_val = float.Parse(first_row_set_value[1..]);
                }
                else
                {
                    set_val = float.Parse(first_row_set_value);
                }
            }

            bool ok = isRunning;
            bool soc_err = false;
            bool fault_err = false;
            bool truck_err = false;
            bool bank_err = false;
            bool can_err = false;
            bool user_abort = false;

            isActive = ok;
            if (ok)
            {
                //Get Load Profile length
                float total_profile_time = 0;
                float duration = 0.0f;

                foreach (DataRow row in dT.Rows)
                {
                    string? duration_to_string = row["Duration"].ToString();
                    if (duration_to_string != null)
                        duration = float.Parse(duration_to_string) * 1000;
                    total_profile_time += duration;
                }

                int increment_row;
                
                //check State of Charge
                if (StateOfCharge_pct <= 55 && ModelNumber.Contains("56A"))
                {
                    MessageBox.Show(
                        " Battery State of Charge must be at least 55%. ",
                        " Power Test Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    isRunning = false;
                    return;
                }
                else if (StateOfCharge_pct <= 70 && (ModelNumber.Contains("39A") || ModelNumber.Contains("55L") || ModelNumber.Contains("71L")))
                {
                    MessageBox.Show(
                        " Battery State of Charge must be at least 70%. ",
                        " Power Test Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    isRunning = false;
                    return;
                }
                //check Tank Pressure
                else if (FuelLevel_pct <= 10)
                {
                    MessageBox.Show(
                        " Fuel Tank Level must be at least 10%. ",
                        " Power Test Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    isRunning = false;
                    return;
                }
                //check truck contactor
                else if (TruckContactor != 1)
                {
                    MessageBox.Show(
                        " Truck Contactor is not closed. ",
                        " Power Test Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    isRunning = false;
                    return;
                }
                //check for faults
                else if (ExtensionMethods.IsUnitFaultActive())
                {
                    MessageBox.Show(
                        " There is an active fault. \n" + 
                        DTC.SPN[CANLayerHelpers.DM01_SuspectParameterNumber].ToString() + ", \n" + DTC.FMI[CANLayerHelpers.DM01_FailureModeIdentifier].ToString(),
                        " Power Test Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    isRunning = false;
                    return;
                }

                Microsoft.Office.Interop.Excel.Application excel = new();
                try
                {
                    SetExcelStartTime(excel, excel_sheet);
                }
                catch { }
                increment_row = 0;

                //set load bank to power value
                switch (LoadBankInUse)
                {
                    case ConnectedLoadBank.NHR:
                        SetPower(power_enable: true, watts: set_val, voltage_enable: false, charge_state: "Discharge");
                        break;
                    case ConnectedLoadBank.CHROMA:
                        PowerSet = (set_val / 1000).ToString();
                        CurrentSet = 300.ToString(); // need max
                        VoltageSet = 20.ToString();
                        PowerChecked = true;
                        CurrentChecked = true;
                        VoltageChecked = true;
                        DischargeChecked = true;
                        ActivateChromaStatic();
                        break;
                    default:
                        break;
                }

                //create new thread to handle stopwatch
                swThread = new Thread(new ThreadStart(HandleProfileStopwatch));
                isThreadRunning = true;
                swThread.Start();

                while (ok && profile_stopwatch.ElapsedMilliseconds < Convert.ToDecimal(first_row_duration) * 1000) //30mins
                {
                    // Break out of loop if any of the following occur

                    // State of Charge dips below 40
                    ok &= StateOfCharge_pct >= 40;
                    if (!ok)
                    {
                        soc_err = true;
                        break;
                    }

                    // A fault matures
                    ok &= !ExtensionMethods.IsUnitFaultActive();
                    if (!ok)
                    {
                        fault_err = true;
                        break;
                    }

                    // The truck contactor is in any state except closed
                    ok &= TruckContactor == 1;
                    if (!ok)
                    {
                        truck_err = true;
                        break;
                    }

                    // The load bank is not doing what it's commanded to do
                    ok &= LoadBankInUse switch
                    {
                        ConnectedLoadBank.NHR => CheckChargeState("Discharge"),
                        ConnectedLoadBank.CHROMA => true,//punt for now
                        _ => false,
                    };
                    if (!ok)
                    {
                        bank_err = true;
                        break;
                    }

                    // CAN timeout (no messages for >5 seconds)
                    ok &= ExtensionMethods.IsUnitConnected();
                    if (!ok)
                    {
                        can_err = true;
                        break;
                    }

                    // User clicks "Abort Test"
                    ok &= isRunning;
                    if (!ok)
                    {
                        user_abort = true;
                        break;
                    }

                    //plot a current/voltage point every 30 seconds
                    //end up with a plot that shows performance in relation to acceptance criteria
                    //assert that Stack Current is not 0
                    if (profile_stopwatch.ElapsedMilliseconds / 1000 > increment_row * 30 && StackCurrent_A > 10)
                    {
                        increment_row++;
                        Task.Run(() =>
                        {
                            try
                            {
                                WriteExcelPoint(excel, excel_sheet, StackCurrent_A.ToString(), StackVoltage_V.ToString(), increment_row);
                            }
                            catch { }
                        }, cancellationToken);
                    }

                    //Update Time remaining
                    float time_left = total_profile_time;
                    if (profile_stopwatch.ElapsedMilliseconds % 1000 == 0)
                    {
                        time_left = total_profile_time - elapsed_time;
                        TimeRemaining = isRunning ? time_left : 0;
                        TimeElapsed_Profiles = elapsed_time / 1000;
                    }
                }

                //Make sure the load bank to set to Standby before any post processing
                try
                {
                    switch (LoadBankInUse)
                    {
                        case ConnectedLoadBank.NHR:
                            Charge(current_enable: false, voltage_enable: false, charge_state: "Standby");
                            break;
                        case ConnectedLoadBank.CHROMA:
                            SetChromaToStandby();
                            break;
                        default:
                            break;
                    }
                }
                catch { }

                //allow the thread to finish
                isThreadRunning = false;
                Thread.Sleep(3000);
                SetExcelEndTime(excel, excel_sheet);
            }

            //Check why test stopped
            if (ok)
            {
                //Alert user that the power test finished
                MessageBox.Show(
                    " Power Test Finished. ",
                    " Power Test Info ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                //Alert user that the power test didn't finish; test was aborted
                if (soc_err)
                {
                    MessageBox.Show(
                        " Power Test Aborted. \n Battery State Of Charge Below 40%",
                        " Power Test Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                else if (fault_err)
                {
                    try
                    {
                        MessageBox.Show(
                            " Power Test Aborted. \n Fault Active. \n " +
                            DTC.SPN[CANLayerHelpers.DM01_SuspectParameterNumber].ToString() + ", \n" + DTC.FMI[CANLayerHelpers.DM01_FailureModeIdentifier].ToString(),
                            " Power Test Info ",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                    catch
                    {
                        MessageBox.Show(
                            " Power Test Aborted. \n Fault Active. \n" +
                            " Unknown Fault. ",
                            " Power Test Info ",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
                else if (truck_err)
                {
                    MessageBox.Show(
                        " Power Test Aborted. \n Truck Contactor Opened. ",
                        " Power Test Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                else if (bank_err)
                {
                    MessageBox.Show(
                        " Power Test Aborted. \n Load Bank Error. ",
                        " Power Test Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                else if (can_err)
                {
                    MessageBox.Show(
                        " Power Test Aborted. \n CAN Timeout. ",
                        " Power Test Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                else if (user_abort)
                {
                    MessageBox.Show(
                        " Power Test Aborted. \n User Aborted Test. ",
                        " Power Test Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show(
                        " Power Test Aborted Unexpectedly. ",
                        " Power Test Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }

            //set run_flag back to false
            isRunning = false;
            isActive = false;

            cancellationToken.ThrowIfCancellationRequested();
        }

        private static void DrainBattery1CAsync()
        {
            //set load bank to drain battery at 60 amps
            switch (LoadBankInUse)
            {
                case ConnectedLoadBank.NHR:
                    Charge(current_enable: true, amps: 60, voltage_enable: false, charge_state: "Discharge");
                    break;
                case ConnectedLoadBank.CHROMA:
                    PowerSet = 12.ToString(); // need max
                    CurrentSet = 60.ToString();
                    VoltageSet = 20.ToString();
                    PowerChecked = true;
                    CurrentChecked = true;
                    VoltageChecked = true;
                    DischargeChecked = true;
                    ActivateChromaStatic();
                    break;
                default:
                    break;
            }
        }

    }
}
