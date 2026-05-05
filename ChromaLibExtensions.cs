/// <summary>
/// Standard usings
/// </summary>
using ScpiNet;
using System.Threading.Tasks;

/// <summary>
/// Inclusion of Projects
/// </summary>
using static Infintium_Service.LoadBankLayer.LoadBankLayerHelpers;

namespace Infintium_Service.LoadBankLayer
{
    public static class ChromaLibExtensions
    {
        /// <summary>
		/// Abort Chroma Output
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
		/// <returns>Chroma Abort</returns>
		public static async Task ChromaAbort(this IScpiConnection conn)
        {
            try
            {
                TryConnect = true;
                await conn.WriteString("ABORt", true);
            }
            catch { TryConnect = false; }
        }

        /// <summary>
		/// Fetch Chroma Output Voltage
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
		/// <returns>Chroma Voltage</returns>
		public static async Task<string> FetchVoltage(this IScpiConnection conn)
        {
            try
            {
                await conn.WriteString("FETCh:VOLTage?", true);
                return await conn.ReadString();
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
		/// Fetch Chroma Output Current
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
		/// <returns>Chroma Current</returns>
		public static async Task<string> FetchCurrent(this IScpiConnection conn)
        {
            try
            {
                await conn.WriteString("FETCh:CURRent?", true);
                return await conn.ReadString();
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
		/// Fetch Chroma Output Power
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
		/// <returns>Chroma Current</returns>
		public static async Task<string> FetchPower(this IScpiConnection conn)
        {
            try
            {
                await conn.WriteString("FETCh:POWer?", true);
                return await conn.ReadString();
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
		/// Fetch Chroma Status Code
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
		/// <returns>Chroma Status Code</returns>
		public static async Task<string> FetchStatus(this IScpiConnection conn)
        {
            try
            {
                await conn.WriteString("FETCh:STATus?", true);
                return await conn.ReadString();
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
		/// Set Chroma System Mode
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
		/// <returns>Chroma System Mode</returns>
		public static async Task SystemMode(this IScpiConnection conn, string mode)
        {
            try
            {
                await conn.WriteString($"SYST:MODE {mode}", true);
            }
            catch { return; }
        }

        /// <summary>
		/// Set Chroma Output Voltage
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
		/// <returns>Chroma Voltage</returns>
		public static async Task SourceVoltage(this IScpiConnection conn, float voltage)
        {
            try
            {
                try
                {
                    await conn.WriteString($"SOURce:VOLTage {voltage}", true);
                }
                catch { return; }
            }
            catch
            {
                return;
            }
        }

        /// <summary>
		/// Set Chroma Output Current
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
		/// <returns>Chroma Current</returns>
		public static async Task SourceCurrent(this IScpiConnection conn, float current)
        {
            try
            {
                await conn.WriteString($"SOURce:CURRent {current}", true);
            }
            catch { return; }
        }

        /// <summary>
		/// Set Chroma Output Power
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
		/// <returns>Chroma Power</returns>
		public static async Task SourcePower(this IScpiConnection conn, float power)
        {
            try
            {
                await conn.WriteString($"SOURce:POWer {power}", true);
            }
            catch { return; }
        }

        /// <summary>
		/// Set Chroma Load Current
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
		/// <returns>Chroma Current</returns>
		public static async Task LoadCurrent(this IScpiConnection conn, float current)
        {
            try
            {
                await conn.WriteString($"LOAD:CURR {current}", true);
            }
            catch { return; }
        }

        /// <summary>
		/// Set Chroma Load Power
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
		/// <returns>Chroma Power</returns>
		public static async Task LoadPower(this IScpiConnection conn, float power)
        {
            try
            {
                await conn.WriteString($"LOAD:POWer {power}", true);
            }
            catch { return; }
        }

        /// <summary>
		/// Set Chroma Output Status
		/// </summary>
		/// <param name="conn">Connection to use for query.</param>
        /// <param name="output">Setting for load bank</param>
		/// <returns>Chroma On/Off Status</returns>
		public static async Task OutputOnOff(this IScpiConnection conn, string output)
        {
            try
            {
                await conn.WriteString($"CONF:OUTP {output}", true);
            }
            catch { return; }
        }
    }
}
