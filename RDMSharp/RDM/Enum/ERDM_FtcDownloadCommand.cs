namespace RDMSharp;

/// <summary>The command of GET:FTC_TRANSFER_DOWNLOAD (E1.37-4, Table A-6). 0x80-0xFF are manufacturer specific.</summary>
public enum ERDM_FtcDownloadCommand : byte
{
    GET_NEXT_PACKET = 1,
    RESEND_LAST_PACKET = 2,
    GET_FILE_CRC = 3,
}
