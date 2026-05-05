using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Timers;
using System.Windows.Forms;
using NHR.NHRDCPowerModule.Interop;
using log4net;

//Common NHR Enums
using LoadBankState = NHR.NHRDCPowerModule.Interop.NHRDCPowerModuleOperatingStateEnum;
using LoadBankMeasure = NHR.NHRDCPowerModule.Interop.NHRDCPowerModuleMeasureEnum;

/// <summary>
/// Inclusion of Projects
/// </summary>
using static Infintium_Service.LoadBankLayer.LoadBankLib;
using static Infintium_Service.LoadBankLayer.LoadBankLayerHelpers;
using Infintium_Service.CANLayer;

namespace Infintium_Service.LoadBankLayer
{
    public class NHRLib
    {
        public static readonly INHRDCPowerModule driver = new NHRDCPowerModule();
        public const NHRDCPowerModuleMeasurementMethodEnum ImmediateMeasure = NHRDCPowerModuleMeasurementMethodEnum.NHRDCPowerModuleMeasurementMethodImmediate;

        /// <summary>
        /// Logging interface for NHRLib
        /// </summary>
        private static readonly ILog log = LogManager.GetLogger(MethodBase.GetCurrentMethod()?.DeclaringType!);

        private static readonly Dictionary<string, float> ImmediateLoadBankMeasure = new()
        {
            { "Voltage", 0 },
            { "Current", 0 },
            { "Power", 0 },
            { "Amp Hours", 0 },
            { "Time Elapsed", 0 },
            { "Amp Hours Charge", 0 },
            { "Amp Hours Discharge", 0 }
        };

        public static void NHRInit()
        {
            try
            {
                // Initialize connection to NHR Load Bank
                driver.Initialize("DC PM 1", false, false, "");
                driver.Remote.LocalLockout = true;
            }
            catch
            {
                TryConnect = false;
                return;
            }

            TryConnect = true;

            //Start measurement timer and set flags
            Init_NHRTimer();
            connect_status = true;
            LoadBankInUse = ConnectedLoadBank.NHR;
        }

        public static void NHRUninit()
        {
            // Uninitialize connection to NHR Load Bank
            driver.Utility.Disable();
            driver.Remote.LocalLockout = false;
            driver.Disposable.Dispose();
            driver.Close();

            //Stop measurement timer and set flags
            NHRTimer.Stop();
            connect_status = false;
            LoadBankInUse = ConnectedLoadBank.NONE;
        }

        private static readonly System.Timers.Timer NHRTimer = new();
        public static void Init_NHRTimer()
        {
            NHRTimer.Interval = 100;
            NHRTimer.Enabled = true;
            NHRTimer.Elapsed += new ElapsedEventHandler(Tick_NHRTimer);
        }

        /// <summary>
        /// Backend work for NHR Measurement timer
        /// </summary>
        /// <param name="sender">Tick Event</param>
        /// <param name="e">Elapsed Event Handler</param>
        private static void Tick_NHRTimer(object? sender, ElapsedEventArgs e)
        {
            if (LoadBankInUse == ConnectedLoadBank.NHR)
            {
                ReadMeasurements();
                UpdateCollection(ImmediateLoadBankMeasure);
            }
            else
            {
                NHRTimer.Stop();
            }

            QueryErrorsCallback();
        }

        private static void ReadMeasurements()
        {
            measurements[0] = LoadBankMeasure.NHRDCPowerModuleMeasureVoltage;
            measurements[1] = LoadBankMeasure.NHRDCPowerModuleMeasureCurrent;
            measurements[2] = LoadBankMeasure.NHRDCPowerModuleMeasurePower;
            measurements[3] = LoadBankMeasure.NHRDCPowerModuleMeasureAmpHour;
            measurements[4] = LoadBankMeasure.NHRDCPowerModuleMeasureAmpHourTime;
            measurements[5] = LoadBankMeasure.NHRDCPowerModuleMeasureAmpHourCharge;
            measurements[6] = LoadBankMeasure.NHRDCPowerModuleMeasureAmpHourDischarge;

            float[] measResult = driver.Input.Measurement.ReadArray(ref measurements, ImmediateMeasure);

            UpdateMeasurements(measResult);
        }

        private static void UpdateMeasurements(float[] measurements)
        {
            lock (ImmediateLoadBankMeasure)
            {
                ImmediateLoadBankMeasure["Voltage"] = measurements[0];
                ImmediateLoadBankMeasure["Current"] = measurements[1];
                ImmediateLoadBankMeasure["Power"] = measurements[2];
                ImmediateLoadBankMeasure["Amp Hours"] = measurements[3];
                ImmediateLoadBankMeasure["Time Elapsed"] = measurements[4];
                ImmediateLoadBankMeasure["Amp Hours Charge"] = measurements[5];
                ImmediateLoadBankMeasure["Amp Hours Discharge"] = measurements[6];
            }
        }

        public static void ActivateNHRStatic()
        {
            float vSet = 0.0f, iSet = 0.0f, pSet = 0.0f;

            // Use try to ensure we have a valid value.
            try
            {
                if (VoltageSet != null)
                    vSet = float.Parse(VoltageSet);
                vSet = Math.Abs(vSet);
            }
            catch { }
            try
            {
                if (CurrentSet != null)
                    iSet = float.Parse(CurrentSet);
                iSet = Math.Abs(iSet);
            }
            catch { }
            try
            {
                if (PowerSet != null)
                    pSet = float.Parse(PowerSet);
                pSet = Math.Abs(pSet);
                pSet *= 1000;
            }
            catch { }

            //Set operating state
            string lookupValue = "NHRDCPowerModuleOperatingState";

            if (DischargeChecked)
            {
                lookupValue += "Discharge";
            }
            else if (ChargeChecked)
            {
                lookupValue += "Charge";
            }
            string debug_direction = DischargeChecked ? "Discharge" : "Charge";

            LoadBankState setState = (LoadBankState)Enum.Parse(typeof(LoadBankState), lookupValue, true);

            try
            {
                driver.Input.Operation.SetState(setState,
                    VoltageChecked, vSet,
                    CurrentChecked, iSet,
                    PowerChecked, pSet,
                    false, 0f);
                isActive = true;

                log.Info("NHR Load Bank Activated.");
                log.Info($"Direction: {debug_direction}");

                if (VoltageChecked)
                {
                    log.Info($"Voltage Set: {vSet}V");
                }
                if (CurrentChecked)
                {
                    log.Info($"Current Set: {iSet}A");
                }
                if (PowerChecked)
                {
                    log.Info($"Power Set: {pSet}W");
                }
            }
            catch
            {
                isActive = false;
                log.Info("Error: NHR Load Bank not Activated.");
            }
        }

        /// <summary>
        /// Sets the load bank to an operating state, allowing it to charge or discharge at a certain current or voltage.
        /// </summary>
        /// <param name="current_enable">enables the ability to set max current</param>
        /// <param name="amps">max current</param>
        /// <param name="voltage_enable">enables the ability to set max/min voltage</param>
        /// <param name="volts">max or min voltage</param>
        /// <param name="charge_state">load bank's operating state:<br/>Charge<br/>Discharge<br/>Off<br/>StandBy<br/>BatteryEmulation</param>
        public static void Charge(bool current_enable, [Optional] float amps, bool voltage_enable, [Optional] float volts, string charge_state)
        {
            //determine operating state
            string operating_state = "NHRDCPowerModuleOperatingState" + charge_state;

            //sets the operation state of load bank with set voltage and current
            //power is set to max and resistance is set to min
            LoadBankState setState = (LoadBankState)Enum.Parse(typeof(LoadBankState), operating_state, true);
            driver.Input.Operation.SetState(setState, voltage_enable, volts, current_enable, amps, false, 0, false, 0);
        }

        /// <summary>
        /// Sets the load bank to an operating state, allowing it to charge or discharge at a certain power setting and voltage.
        /// </summary>
        /// <param name="power_enable">enables the ability to set max or min power</param>
        /// <param name="watts">max or min power</param>
        /// <param name="voltage_enable">enables the ability to set max/min voltage</param>
        /// <param name="volts">max or min voltage</param>
        /// <param name="charge_state">load bank's operating state:<br/>Charge<br/>Discharge<br/>Off<br/>StandBy<br/>BatteryEmulation</param>
        public static void SetPower(bool power_enable, float watts, bool voltage_enable, [Optional] float volts, string charge_state)
        {
            //determine operating state
            string operating_state = "NHRDCPowerModuleOperatingState" + charge_state;

            //sets the operation state of load bank with set voltage and current
            //power is set to max and resistance is set to min
            LoadBankState setState = (LoadBankState)Enum.Parse(typeof(LoadBankState), operating_state, true);
            driver.Input.Operation.SetState(setState, voltage_enable, volts, false, 0, power_enable, watts, false, 0);
        }

        public static void SetNHRToStandby()
        {
            try
            {
                if (isOn)
                {
                    if (isActive)
                    {
                        //Set the load bank to Standby
                        Charge(current_enable: false, voltage_enable: false, charge_state: "Standby");
                        isOn = true;
                    }
                    else
                    {
                        //Set the load bank to Off
                        Charge(current_enable: false, voltage_enable: false, charge_state: "Off");
                        isOn = false;
                    }
                }
                else
                {
                    if (ErrorMessage_NHR.Contains("Battery not detected. Output is off."))
                    {
                        isOn = false;
                    }
                    else
                    {
                        //Set the load bank to Standby
                        Charge(current_enable: false, voltage_enable: false, charge_state: "Standby");
                        isOn = true;
                    }
                }

                log.Info("NHR Load Bank set to Standby");
            }
            catch { }
        }

        public static void ResetAmpHours(CancellationToken cancellationToken)
        {
            try
            {
                driver.Input.Measurement.Reset(LoadBankMeasure.NHRDCPowerModuleMeasureAmpHour);
                cancellationToken.ThrowIfCancellationRequested();
            }
            catch { }
        }

        public static void ClearErrors(CancellationToken cancellationToken)
        {
            driver.ClearErrors();
            ErrorActive_NHR = false;
            cancellationToken.ThrowIfCancellationRequested();
        }

        public static void QueryErrors(CancellationToken cancellationToken)
        {
            driver.Utility.ErrorQuery(ref ErrorCode_NHR, ref ErrorMessage_NHR);

            if (ErrorCode_NHR != 0)
            {
                ErrorActive_NHR = true;
                driver.ClearErrors();
                LoadBankError_NHR = ErrorMessage_NHR[(ErrorMessage_NHR.LastIndexOf(":") + 1)..];
            }

            cancellationToken.ThrowIfCancellationRequested();
        }

        public static void RunNHRProfile(string load_profile, string? profile_type, int loops)
        {
            //Load Profile CSV to Datatable
            DataTable dT = CsvToDataTable.ConvertCsvToDataTable(Path.GetFullPath(load_profile));

            //Reset Amp Hour accumulation
            try
            {
                driver.Input.Measurement.Reset(LoadBankMeasure.NHRDCPowerModuleMeasureAmpHour);
            }
            catch { }

            bool ok = isRunning;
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

                Console.WriteLine($"Begin Test using load profile \"{load_profile}\"");

                var loop_count = 0;
                while (loop_count < loops)
                {
                    //Go through each row in the Load Profile
                    foreach (DataRow row in dT.Rows)
                    {
                        //Ensure each column is present in CSV before proceeding
                        try { var col0 = row["#Index"]; }
                        catch
                        {
                            //Alert user that the column headers aren't correct
                            MessageBox.Show(
                                " No such column header \"#Index\" was found in the profile. \n Please edit the column headers of the selected CSV. ",
                                " Error ",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error);
                            break;
                        }
                        try { var col1 = row["Duration"]; }
                        catch
                        {
                            //Alert user that the column headers aren't correct
                            MessageBox.Show(
                                " No such column header \"Duration\" was found in the profile. \n Please edit the column headers of the selected CSV. ",
                                " Error ",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error);
                            break;
                        }
                        try { var col2 = row["Set Value"]; }
                        catch
                        {
                            //Alert user that the column headers aren't correct
                            MessageBox.Show(
                                " No such column header \"Set Value\" was found in the profile. \n Please edit the column headers of the selected CSV. ",
                                " Error ",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error);
                            break;
                        }

                        //get row duration in milliseconds
                        string? duration_to_string = row["Duration"].ToString();
                        if (duration_to_string != null)
                        {
                            duration = float.Parse(duration_to_string) * 1000;
                        }

                        string charge_state_from_dT;
                        string? set_value_from_csv = row["Set Value"].ToString();
                        if (set_value_from_csv != null)
                        {
                            if (set_value_from_csv[..1] == "-")
                            {
                                charge_state_from_dT = "Discharge";
                                float set_val = float.Parse(set_value_from_csv[1..], CultureInfo.InvariantCulture.NumberFormat);
                                if (set_val >= 600)
                                {
                                    if (profile_type == "Current") set_val = 599;
                                    else if (set_val >= 36000) set_val = 35999;
                                }
                                try
                                {
                                    if (profile_type == "Current")
                                    {
                                        Charge(current_enable: true, amps: set_val,
                                               voltage_enable: false,
                                               charge_state: charge_state_from_dT);
                                    }
                                    else if (profile_type == "Power (W)")
                                    {
                                        SetPower(power_enable: true, watts: set_val,
                                                 voltage_enable: false,
                                                 charge_state: charge_state_from_dT);
                                    }
                                    else if (profile_type == "Power (kW)")
                                    {
                                        set_val *= 1000;
                                        SetPower(power_enable: true, watts: set_val,
                                                 voltage_enable: false,
                                                 charge_state: charge_state_from_dT);
                                    }
                                }
                                catch { }
                            }
                            else
                            {
                                charge_state_from_dT = "Charge";
                                float set_val = float.Parse(set_value_from_csv, CultureInfo.InvariantCulture.NumberFormat);
                                if (set_val >= 600)
                                {
                                    if (profile_type == "Current") set_val = 599;
                                    else if (set_val >= 36000) set_val = 35999;
                                }
                                try
                                {
                                    if (profile_type == "Current")
                                    {
                                        Charge(current_enable: true, amps: set_val,
                                               voltage_enable: false,
                                               charge_state: charge_state_from_dT);
                                    }
                                    else if (profile_type == "Power (W)")
                                    {
                                        SetPower(power_enable: true, watts: set_val,
                                                 voltage_enable: false,
                                                 charge_state: charge_state_from_dT);
                                    }
                                    else if (profile_type == "Power (kW)")
                                    {
                                        set_val *= 1000;
                                        SetPower(power_enable: true, watts: set_val,
                                                 voltage_enable: false,
                                                 charge_state: charge_state_from_dT);
                                    }
                                }
                                catch { }
                            }
                        }

                        //create new thread to handle stopwatch
                        swThread = new Thread(new ThreadStart(HandleProfileStopwatch));
                        isThreadRunning = true;
                        swThread.Start();

                        //hold charge state for the row duration
                        while (elapsed_time < duration && ok)
                        {
                            ok &= isRunning;// && NHRLib.CheckChargeState(charge_state_from_dT);// && UnitIsHealthy()...;
                            //ok &= ExtensionMethods.IsUnitConnected();
                            //ok &= !ExtensionMethods.IsUnitFaultActive();
                            isActive = ok;
                            elapsed_time = profile_stopwatch.ElapsedMilliseconds;
                            TimeElapsed_Profiles = elapsed_time / 1000;
                        }
                        if (!ok)
                        {
                            try
                            {
                                Charge(current_enable: false, voltage_enable: false, charge_state: "Standby");
                            }
                            catch { }
                            Console.WriteLine("Test Aborted at line " + row[0].ToString() + " of the load profile");
                            break;
                        }

                        //allow the thread to finish
                        isThreadRunning = false;
                        
                        //record row so the console can show after discharge loop
                        row_num = row[0].ToString();

                        total_profile_time -= duration;
                        try
                        {
                            TimeRemaining = isRunning ? total_profile_time : 0;
                        }
                        catch { }

                        //break out of the for-each loop
                        if (!ok) break;

                    }

                    //break out of the while loop
                    if (!ok) break;

                    loop_count++;
                }

                //Make sure the load bank to set to Standby before throwing any MessageBoxes
                try
                {
                    Charge(current_enable: false, voltage_enable: false, charge_state: "Standby");
                }
                catch { }

                if (ok)
                {
                    //Alert user that the load profile finished
                    MessageBox.Show(
                        " Load Profile Finished. ",
                        " Load Profile Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                else
                {
                    //Alert user that the load profile didn't finish; test was aborted
                    MessageBox.Show(
                        " Load Profile Aborted. ",
                        " Load Profile Info ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }

                Console.WriteLine("Completed " + row_num + " rows in the load profile.");

                try
                {
                    //Append Amp Hour totals
                    AmpHoursPositive_Result_NHR += AmpHoursPositiveCycle_Result_NHR;
                }
                catch { }

            }

            //Set the load bank to Standby and reset time remaining binding
            try
            {
                Charge(current_enable: false, voltage_enable: false, charge_state: "Standby");
                TimeRemaining = 0;
            }
            catch { }

            //set run_flag back to false
            isRunning = false;
            isActive = false;
        }

        /// <summary>
        /// Verifies that the operating state of the load bank matches the operating command
        /// </summary>
        /// <param name="charge_state">charging state to be checked</param>
        /// <returns>true if operating state matches charge_state; false otherwise</returns>
        public static bool CheckChargeState(string charge_state)
        {
            charge_state = "NHRDCPowerModuleOperatingState" + charge_state;

            LoadBankState getState = new();
            bool voltage_enable = new();
            bool current_enable = new();
            bool power_enable = new();
            bool resistance_enable = new();
            float voltage, current, power, resistance;

            lock (ImmediateLoadBankMeasure)
            {
                voltage = ImmediateLoadBankMeasure["Voltage"];
                current = ImmediateLoadBankMeasure["Current"];
                power = ImmediateLoadBankMeasure["Power"];
                resistance = 0;
            }

            driver.Input.Operation.GetState(ref getState,
                ref voltage_enable, ref voltage,
                ref current_enable, ref current,
                ref power_enable, ref power,
                ref resistance_enable, ref resistance);
            
            //set isOn bool to true is bank is not off
            isOn = getState.ToString() != "NHRDCPowerModuleOperatingStateOff";

            //assert charge state is operating state
            return charge_state == getState.ToString();
        }

        /// <summary>
        /// Help function to reassign the NHR Measurements
        /// </summary>
        public static void UpdateNHRValues()
        {
            measurements[0] = LoadBankMeasure.NHRDCPowerModuleMeasureVoltage;
            measurements[1] = LoadBankMeasure.NHRDCPowerModuleMeasureCurrent;
            measurements[2] = LoadBankMeasure.NHRDCPowerModuleMeasurePower;
            measurements[3] = LoadBankMeasure.NHRDCPowerModuleMeasureAmpHour;
            measurements[4] = LoadBankMeasure.NHRDCPowerModuleMeasureAmpHourTime;
            measurements[5] = LoadBankMeasure.NHRDCPowerModuleMeasureAmpHourCharge;
            measurements[6] = LoadBankMeasure.NHRDCPowerModuleMeasureAmpHourDischarge;

            float[] measResult = driver.Input.Measurement.ReadArray(ref measurements, ImmediateMeasure);

            ImmediateLoadBankMeasure["Voltage"] = measResult[0];
            ImmediateLoadBankMeasure["Current"] = measResult[1];
            ImmediateLoadBankMeasure["Power"] = measResult[2];
            ImmediateLoadBankMeasure["Amp Hours"] = measResult[3];
            ImmediateLoadBankMeasure["Time Elapsed"] = measResult[4];
            ImmediateLoadBankMeasure["Amp Hours Charge"] = measResult[5];
            ImmediateLoadBankMeasure["Amp Hours Discharge"] = measResult[6];
        }

        /// <summary>
        /// Adds the non-negative difference of amp hours from discharging to a cumulative total
        /// </summary>
        public static void AccumulateNegativeAH()
        {
            //get previous amp hour total
            float AmpHourDischarge_prev = ImmediateLoadBankMeasure["Amp Hours Discharge"];

            //get this amp hour total
            ImmediateLoadBankMeasure["Amp Hours Discharge"] = driver.Input.Measurement.Read(LoadBankMeasure.NHRDCPowerModuleMeasureAmpHourDischarge, ImmediateMeasure);

            //get non-negative difference between the last two amp hour totals
            float AmpHourDischarge_nnd = Math.Abs(ImmediateLoadBankMeasure["Amp Hours Discharge"] - AmpHourDischarge_prev);

            //add non-negative difference to cumulative discharge amp hour total
            AmpHoursNegativeCycle_Result_NHR = Math.Abs(ImmediateLoadBankMeasure["Amp Hours Discharge"]) + AmpHourDischarge_nnd;
        }

        /// <summary>
        /// Adds the non-negative difference of amp hours from charging to a cumulative total
        /// </summary>
        public static void AccumulatePositiveAH()
        {
            //get previous amp hour total
            float AmpHourCharge_prev = AmpHourCharge_NHR;

            //get this amp hour total
            AmpHourCharge_NHR = driver.Input.Measurement.Read(LoadBankMeasure.NHRDCPowerModuleMeasureAmpHourCharge, ImmediateMeasure);

            //get non-negative difference between the last two amp hour totals
            float AmpHourCharge_nnd = Math.Abs(AmpHourCharge_NHR - AmpHourCharge_prev);

            //add non-negative difference to cumulative charge amp hour total
            AmpHoursPositiveCycle_Result_NHR = Math.Abs(AmpHourCharge_NHR) + AmpHourCharge_nnd; //Abs() for sanity check
        }
    }
}
