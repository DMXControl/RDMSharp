using System;

namespace RDMSharp;

/// <summary>The capabilities of a file of File Transfer Control (E1.37-4, Table A-7). Bits 27-31 are manufacturer specific.</summary>
[Flags]
public enum ERDM_FtcCapabilities : uint
{
    NONE = 0,
    ACCEPT_UPLOAD = 1u << 0,
    ACCEPT_DOWNLOAD = 1u << 1,
    PROCESS_FILECRC = 1u << 2,
    PROCESS_PACKETCRC = 1u << 3,
    GENERATE_FILECRC = 1u << 4,
    GENERATE_PACKETCRC = 1u << 5,
    DOWNLOAD_KEY = 1u << 6,
    BOOTLOADER_SWITCH = 1u << 7,
    NSC_NO_INTERLEAVE = 1u << 8,
    NSC_IGNORE = 1u << 9,
    FUNCTIONAL_LIMIT = 1u << 10,
    E137_LOCK = 1u << 12,
    OTHER_LOCK = 1u << 13,
    ACCEPT_BROADCASTS = 1u << 15,
    FAIL_MAY_BRICK = 1u << 16,
    ALTERNATE_ERROR_RECOVERY = 1u << 17,
    TESTMODE_SUPPORTED = 1u << 23,
}
