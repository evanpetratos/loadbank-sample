/// <summary>
/// Standard usings
/// </summary>
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Threading;
using ScpiNet;
using log4net;

/// <summary>
/// Inclusion of Projects
/// </summary>
using static Infintium_Service.LoadBankLayer.LoadBankLib;
using static Infintium_Service.LoadBankLayer.LoadBankLayerHelpers;
using Infintium_Service.CANLayer;

namespace Infintium_Service.LoadBankLayer
{
    public class ChromaLib
    {
        static readonly IScpiConnection connection = new TcpScpiConnection("169.254.187.185", 5025, timeout: 30000);
        static readonly IScpiConnection connection_OnOff = new TcpScpiConnection("169.254.187.185", 5025, timeout: 30000);
        static readonly IScpiConnection connection_Sys_Mode = new TcpScpiConnection("169.254.187.185", 5025, timeout: 30000);
        static readonly IScpiConnection connection_read_metrics = new TcpScpiConnection("169.254.187.185", 5025, timeout: 30000);
        static readonly IScpiConnection connection_SourceLoad_I = new TcpScpiConnection("169.254.187.185", 5025, timeout: 30000);
        static readonly IScpiConnection connection_SourceLoad_P = new TcpScpiConnection("169.254.187.185", 5025, timeout: 30000);
        static readonly IScpiConnection connection_Source_V = new TcpScpiConnection("169.254.187.185", 5025, timeout: 30000);

        static int read_metric_counter = 0;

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

        public static void ChromaInit()
        {
            //Make TCP Connection
            Connect();

            //Send a test message for connection success/failure feedback
            Thread.Sleep(500);
            SendAbort();
            Thread.Sleep(500);

            if (TryConnect)
            {
                //Start measurement timer and set flags
                ChromaTimer.Start();
                connect_status = true;
                LoadBankInUse = ConnectedLoadBank.CHROMA;
            }
            else
            {
                ChromaUninit();
            }
        }

        public static void ChromaUninit()
        {
            //Stop measurement timer and set flags
            connect_status = false;
            LoadBankInUse = ConnectedLoadBank.NONE;

            //Terminate TCP Connection
            Disconnect();
        }

        private static readonly DispatcherTimer ChromaTimer = new();
        public static void Init_ChromaTimer()
        {
            ChromaTimer.Interval = TimeSpan.FromMilliseconds(333);
            ChromaTimer.Tick += new EventHandler(Tick_ChromaTimer);
            ChromaTimer.Start();
        }

        /// <summary>
        /// Backend work for NHR Measurement timer
        /// </summary>
        /// <param name="sender">Tick Event</param>
        /// <param name="e">Elapsed Event Handler</param>
        private static void Tick_ChromaTimer(object? sender, EventArgs e)
        {
            if (LoadBankInUse == ConnectedLoadBank.CHROMA)
            {
                switch (read_metric_counter % 3)
                {
                    case 0:
                        ReadVoltage();
                        break;
                    case 1:
                        ReadCurrent();
                        break;
                    case 2:
                        ReadPower();
                        break;
                }
                read_metric_counter++;
                UpdateCollection(ImmediateLoadBankMeasure);
            }
            else
            {
                ChromaTimer.Stop();
            }
        }

        public static async void Connect()
        {
            await connection.Open();
            await connection_OnOff.Open();
            await connection_Sys_Mode.Open();
            await connection_read_metrics.Open();
            await connection_SourceLoad_I.Open();
            await connection_SourceLoad_P.Open();
            await connection_Source_V.Open();
        }

        public static void Disconnect()
        {
            connection.Close();
            Thread.Sleep(500);
            connection_OnOff.Close();
            Thread.Sleep(500);
            connection_Sys_Mode.Close();
            Thread.Sleep(500);
            connection_read_metrics.Close();
            Thread.Sleep(500);
            connection_SourceLoad_I.Close();
            Thread.Sleep(500);
            connection_SourceLoad_P.Close();
            Thread.Sleep(500);
            connection_Source_V.Close();
            Thread.Sleep(500);
        }

        public static void ActivateChromaStatic()
        {
            // Set default values
            float vSet;
            if (DischargeChecked)
            {
                vSet = 20.0f;
            }
            else if (ChargeChecked)
            {
                vSet = 60.0f;
            }
            else
            {
                return;
            }
            float iSet = 300.0f, pSet = 12.0f;
            string debug_direction = DischargeChecked ? "Discharge" : "Charge";

            // Set metric values from user input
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

            // Check for charge/discharge and set bank
            try
            {
                if (DischargeChecked)
                {
                    if (VoltageChecked)
                    {
                        SetSourceVoltage(vSet);
                    }
                    if (CurrentChecked)
                    {
                        SetLoadCurrent(iSet);
                    }
                    if (PowerChecked)
                    {
                        SetLoadPower(pSet);
                    }
                }
                else if (ChargeChecked)
                {
                    if (VoltageChecked)
                    {
                        SetSourceVoltage(vSet);
                    }
                    if (CurrentChecked)
                    {
                        SetSourceCurrent(iSet);
                    }
                    if (PowerChecked)
                    {
                        SetSourcePower(pSet);
                    }
                }
                else
                {
                    return;
                }

                // Activate source/load
                ConfigureOutput("ON");
                isActive = true;

                log.Info("Chroma Load Bank Activated.");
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
                log.Info("Error: Chroma Load Bank not Activated.");
            }
        }

        public static void SetChromaToStandby()
        {
            try
            {
                //Set the load bank to Standby
                ConfigureOutput("OFF");
                log.Info("Chroma Load Bank set to Standby.");
            }
            catch
            {
                log.Info("Error: Chroma Load Bank not set to Standby.");
            }
        }

        public static void RunChromaProfile(string load_profile, string? profile_type, int loops)
        {
            //Load Profile CSV to Datatable
            DataTable dT = CsvToDataTable.ConvertCsvToDataTable(Path.GetFullPath(load_profile));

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

                ///Maybe remove the first value code if the connections are fine.
                //Set the first value
                try { var column = dT.Rows[0]["Set Value"]; }
                catch
                {
                    //Alert user that the column headers aren't correct
                    MessageBox.Show(
                        " No such column header \"Set Value\" was found in the profile. \n Please edit the column headers of the selected CSV. ",
                        " Error ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }

                string? first_row_set_value = dT.Rows[0]["Set Value"].ToString();
                if (first_row_set_value != null)
                {
                    if (first_row_set_value[..1] == "-")
                    {
                        float set_val = float.Parse(first_row_set_value[1..]);
                        if (set_val >= 300)
                        {
                            if (profile_type == "Current") set_val = 299;
                            else if (set_val >= 12000) set_val = 11999;
                        }
                        try
                        {
                            SetSystemMode("SOURCE-LOAD");
                            if (profile_type == "Current")
                            {
                                SetSourceVoltage(20);
                                SetLoadCurrent(set_val);
                            }
                            else if (profile_type == "Power (W)")
                            {
                                SetSourceVoltage(20);
                                SetLoadPower(set_val);
                            }
                            else if (profile_type == "Power (kW)")
                            {
                                set_val *= 1000;
                                SetSourceVoltage(20);
                                SetLoadPower(set_val);
                            }
                            ConfigureOutput("ON");
                        }
                        catch { }
                    }
                    else
                    {
                        float set_val = float.Parse(first_row_set_value);
                        if (set_val >= 300)
                        {
                            if (profile_type == "Current") set_val = 299;
                            else if (set_val >= 12000) set_val = 11999;
                        }
                        try
                        {
                            if (profile_type == "Current")
                            {
                                SetSourceVoltage(60);
                                SetSourceCurrent(set_val);
                            }
                            else if (profile_type == "Power (W)")
                            {
                                SetSourceVoltage(60);
                                SetSourcePower(set_val);
                            }
                            else if (profile_type == "Power (kW)")
                            {
                                set_val *= 1000;
                                SetSourceVoltage(60);
                                SetSourcePower(set_val);
                            }
                            ConfigureOutput("ON");
                        }
                        catch { }
                    }
                }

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
                        string? set_value_from_csv = row["Set Value"].ToString();
                        if (set_value_from_csv != null)
                        {
                            if (set_value_from_csv[..1] == "-")
                            {
                                float set_val = float.Parse(set_value_from_csv[1..]);
                                if (set_val >= 300)
                                {
                                    if (profile_type == "Current") set_val = 299;
                                    else if (set_val >= 12000) set_val = 11999;
                                }
                                try
                                {
                                    if (profile_type == "Current")
                                    {
                                        SetSourceVoltage(20);
                                        SetLoadCurrent(set_val);
                                    }
                                    else if (profile_type == "Power (W)")
                                    {
                                        SetSourceVoltage(20);
                                        SetLoadPower(set_val);
                                    }
                                    else if (profile_type == "Power (kW)")
                                    {
                                        set_val *= 1000;
                                        SetSourceVoltage(20);
                                        SetLoadPower(set_val);
                                    }
                                }
                                catch { }
                            }
                            else
                            {
                                float set_val = float.Parse(set_value_from_csv);
                                if (set_val >= 300)
                                {
                                    if (profile_type == "Current") set_val = 299;
                                    else if (set_val >= 12000) set_val = 11999;
                                }
                                try
                                {
                                    if (profile_type == "Current")
                                    {
                                        SetSourceVoltage(60);
                                        SetSourceCurrent(set_val);
                                    }
                                    else if (profile_type == "Power (W)")
                                    {
                                        SetSourceVoltage(60);
                                        SetSourcePower(set_val);
                                    }
                                    else if (profile_type == "Power (kW)")
                                    {
                                        set_val *= 1000;
                                        SetSourceVoltage(60);
                                        SetSourcePower(set_val);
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
                            ok &= isRunning;
                            ok &= ExtensionMethods.IsUnitConnected();
                            ok &= !ExtensionMethods.IsUnitFaultActive();
                            isActive = ok;
                            elapsed_time = profile_stopwatch.ElapsedMilliseconds;
                            TimeElapsed_Profiles = elapsed_time / 1000;
                        }
                        if (!ok)
                        {
                            SetChromaToStandby();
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
                SetChromaToStandby();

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
            }
            //Set the load bank to Standby and reset time remaining binding
            SetChromaToStandby();
            TimeRemaining = 0;


            //set run_flag back to false
            isRunning = false;
            isActive = false;
        }

        private static async void SendAbort()
        {
            try
            {
                await connection.ChromaAbort();
            }
            catch { }
        }

        private static async void ReadVoltage()
        {
            string voltage = await connection_read_metrics.FetchVoltage();
            float voltMeas = float.TryParse(voltage, out _) ? float.Parse(voltage) : 0.0f;
            lock (ImmediateLoadBankMeasure)
            {
                ImmediateLoadBankMeasure["Voltage"] = voltMeas;
            }
        }

        private static async void ReadCurrent()
        {
            string current = await connection_read_metrics.FetchCurrent();
            float currMeas = float.TryParse(current, out _) ? float.Parse(current) : 0.0f;
            lock (ImmediateLoadBankMeasure)
            {
                ImmediateLoadBankMeasure["Current"] = currMeas;
            }
        }

        private static async void ReadPower()
        {
            string power = await connection_read_metrics.FetchPower();
            float powMeas = float.TryParse(power, out _) ? float.Parse(power) : 0.0f;
            lock (ImmediateLoadBankMeasure)
            {
                ImmediateLoadBankMeasure["Power"] = powMeas;
            }
        }

        private static async void SetSystemMode(string mode)
        {
            await connection_Sys_Mode.SystemMode(mode);
        }

        private static async void SetSourceVoltage(float voltage)
        {
            await connection_Source_V.SourceVoltage(voltage);
        }

        private static async void SetSourceCurrent(float current)
        {
            await connection_SourceLoad_I.SourceCurrent(current);
        }

        private static async void SetSourcePower(float power)
        {
            await connection_SourceLoad_P.SourcePower(power);
        }

        private static async void SetLoadCurrent(float current)
        {
            await connection_SourceLoad_I.LoadCurrent(current);
        }

        private static async void SetLoadPower(float power)
        {
            await connection_SourceLoad_P.LoadPower(power);
        }

        private static async void ConfigureOutput(string output)
        {
            await connection_OnOff.OutputOnOff(output);
        }
    }
}
