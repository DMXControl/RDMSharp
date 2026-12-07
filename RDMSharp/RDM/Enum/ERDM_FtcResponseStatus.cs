namespace RDMSharp;

/// <summary>
/// The ResponseStatus of a File Transfer Control response (E1.37-4, Table A-3). 0x1B-0x7E are reserved, 0x80-0xFF are manufacturer
/// specific. The meaning of the ResponseData depends on it.
/// </summary>
public enum ERDM_FtcResponseStatus : byte
{
    STATUS_OK = 0,
    /// <summary>The upload is initiated: the Responder accepts the transfer of file data.</summary>
    INITOK_UL = 1,
    /// <summary>The download is initiated: the Responder sends file data.</summary>
    INITOK_DL = 2,
    STATUS_IN_PROGRESS = 3,
    TRANSFER_COMPLETE = 4,
    MODAL_ERROR = 5,
    SWITCH_TO_BOOTLOADER = 6,
    SESSIONID_MISMATCH = 7,
    UNSUPPORTED_FILEID = 8,
    FILE_NOT_COMPATIBLE = 9,
    FILE_NOT_AVAILABLE = 10,
    PACKET_CRC_ERROR = 11,
    FILE_CRC_ERROR = 12,
    VALIDATION_ERROR = 13,
    E137_LOCKACTIVE = 16,
    OTHER_LOCKACTIVE = 17,
    WRITE_PROTECT = 18,
    INVALID_DIRECTION = 19,
    OFFSET_ERROR = 20,
    FILESIZE_ERROR = 21,
    FTCVERSION_ERROR = 22,
    FILE_CRC_NOT_SUPPORTED = 23,
    DOWNLOAD_KEY_REQUIRED = 24,
    DOWNLOAD_FILE_CRC = 25,
    DOWNLOAD_COMMAND_ERROR = 26,
    UNRESOLVED_ERROR = 127,
}
