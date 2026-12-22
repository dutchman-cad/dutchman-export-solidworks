using System;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;

namespace Dutchman.Export.Sw
{
    /// <summary>Finds the SolidWorks the person already has open. It never starts one.</summary>
    public static class RunningSolidWorks
    {
        public const string ProgId = "SldWorks.Application";
        private const int NotRegistered = unchecked((int)0x80040154); // REGDB_E_CLASSNOTREG
        private const int InvalidProgId = unchecked((int)0x800401F3); // CO_E_CLASSSTRING
        private const int NotRunning = unchecked((int)0x800401E3);    // MK_E_UNAVAILABLE

        /// <summary>The running SolidWorks, or an exception with one sentence saying why there is none.</summary>
        public static ISldWorks Attach()
        {
            CallLog.Step("attach");
            try
            {
                return (ISldWorks)Marshal.GetActiveObject(ProgId);
            }
            catch (COMException ex)
            {
                if (ex.ErrorCode == NotRegistered || ex.ErrorCode == InvalidProgId)
                    throw new InvalidOperationException("SolidWorks is not registered on this computer (" + ProgId + ")");
                if (ex.ErrorCode == NotRunning)
                    // Windows hides a running program from one that has other rights.
                    throw new InvalidOperationException("no running SolidWorks was found; open it first, and run this program"
                        + " as the same user, not as administrator unless SolidWorks is too");
                throw new InvalidOperationException("SolidWorks could not be reached: " + ex.Message);
            }
        }
    }
}
