using System.ComponentModel;

namespace RDMSharp;

public enum EManufacturer : ushort
{
    [Description("ESTA")]
    ESTA = 0x0000,
    [Description("GEE")]
    GEE = 0x0001,
    [Description("Abstract AVR Ltd.")]
    Abstract_AVR_Ltd = 0x0002,
    [Description("Chromatech Lighting Co., Ltd.")]
    Chromatech_Lighting_Co_Ltd = 0x0003,
    [Description("Tauran")]
    Tauran = 0x0007,
    [Description("Guangdong Nanguang Photo & Video Systems Co., Ltd.")]
    Guangdong_Nanguang_Photo_and_Video_Systems_Co_Ltd = 0x0008,
    [Description("Aputure Imaging Industries Co., Ltd.")]
    Aputure_Imaging_Industries_Co_Ltd = 0x0009,
    [Description("Interactive Imagination Ltd.")]
    Interactive_Imagination_Ltd = 0x000A,
    [Description("Phospec Industries Inc.")]
    Phospec_Industries_Inc = 0x000B,
    [Description("WAC Lighting Co.")]
    WAC_Lighting_Co = 0x000C,
    [Description("Guangzhou Haoteng Lighting Co., Ltd.")]
    Guangzhou_Haoteng_Lighting_Co_Ltd = 0x000D,
    [Description("Yaoxing Lighting Equipment (Guanghzou) Co., Ltd.")]
    Yaoxing_Lighting_Equipment_Guanghzou_Co_Ltd = 0x000E,
    [Description("Shenzhen L-Thinker Technology Co., Ltd.")]
    Shenzhen_L_Thinker_Technology_Co_Ltd = 0x000F,
    [Description("Dongguan Mi Xing Electronic Technology Co., Ltd.")]
    Dongguan_Mi_Xing_Electronic_Technology_Co_Ltd = 0x0010,
    [Description("Beijing Kedeshengye Technology Service Co., Ltd.")]
    Beijing_Kedeshengye_Technology_Service_Co_Ltd = 0x0011,
    [Description("Apex Pro Light Co., Ltd.")]
    Apex_Pro_Light_Co_Ltd = 0x0012,
    [Description("Litemover BV")]
    Litemover_BV = 0x0013,
    [Description("SIRS Electronics, Inc.")]
    SIRS_Electronics_Inc = 0x0014,
    [Description("Lumencraft Lighting Solutions")]
    Lumencraft_Lighting_Solutions = 0x0015,
    [Description("Shenzhen Xuntek Electronics Co., Ltd")]
    Shenzhen_Xuntek_Electronics_Co_Ltd = 0x0016,
    [Description("Ereimul")]
    Ereimul = 0x0017,
    [Description("Macroblock, Inc.")]
    Macroblock_Inc = 0x0018,
    [Description("Odelic Co., Ltd.")]
    Odelic_Co_Ltd = 0x0019,
    [Description("DLL Ltd.")]
    DLL_Ltd = 0x001A,
    [Description("Changsha Sunrise Electronic Technology Co. Ltd.")]
    Changsha_Sunrise_Electronic_Technology_Co_Ltd = 0x001B,
    [Description("Kindwin Technology (HK) Ltd.")]
    Kindwin_Technology_HK_Ltd = 0x001C,
    [Description("Luminator Technology Group")]
    Luminator_Technology_Group = 0x001D,
    [Description("Shenzhen Lumi Lime Technology Limited")]
    Shenzhen_Lumi_Lime_Technology_Limited = 0x001E,
    [Description("Wattle IT")]
    Wattle_IT = 0x0020,
    [Description("Electric Foundry Ltd.")]
    Electric_Foundry_Ltd = 0x0021,
    [Description("PixelFLEX, LLC")]
    PixelFLEX_LLC = 0x0022,
    [Description("Blackbezt Lighting Technology Co., Ltd.")]
    Blackbezt_Lighting_Technology_Co_Ltd = 0x0057,
    [Description("Big Dipper Laser Science and Technology Co.,Ltd.")]
    Big_Dipper_Laser_Science_and_Technology_Co_Ltd = 0x0058,
    [Description("Laysion Lighting Technology Co., Ltd.")]
    Laysion_Lighting_Technology_Co_Ltd = 0x0059,
    [Description("TPD Lighting")]
    TPD_Lighting = 0x005A,
    [Description("AIMTECH Electronik Tasarim Ltd. Sti.")]
    AIMTECH_Electronik_Tasarim_Ltd_Sti = 0x006A,
    [Description("SALZBRENNER media GmbH")]
    SALZBRENNER_media_GmbH = 0x006B,
    [Description("Flash-Butrym Sp.J.")]
    Flash_Butrym_Sp_J = 0x006C,
    [Description("AA Tasarim Ltd.")]
    AA_Tasarim_Ltd = 0x006D,
    [Description("WHITEvoid GmbH")]
    WHITEvoid_GmbH = 0x006E,
    [Description("AC Power Distribution/ACT Lighting Inc.")]
    AC_Power_Distribution_ACT_Lighting_Inc = 0x006F,
    [Description("Instalighting GmbH")]
    Instalighting_GmbH = 0x0070,
    [Description("Guangzhou Huaxinyuan Electronics Co., Ltd.")]
    Guangzhou_Huaxinyuan_Electronics_Co_Ltd = 0x0071,
    [Description("Guangzhou Zenith Aurora Lighting Co., Ltd.")]
    Guangzhou_Zenith_Aurora_Lighting_Co_Ltd = 0x0072,
    [Description("Meijay Technologies Co., Ltd.")]
    Meijay_Technologies_Co_Ltd = 0x0073,
    [Description("Thomann GmbH")]
    Thomann_GmbH = 0x0074,
    [Description("ODELI")]
    ODELI = 0x0075,
    [Description("R. S. Schwarze Elektrotechnik Moderne Industrieelektronik GmbH")]
    R_S_Schwarze_Elektrotechnik_Moderne_Industrieelektronik_GmbH = 0x0076,
    [Description("CHAMP Licht")]
    CHAMP_Licht = 0x0077,
    [Description("Andy Lighting Technology Group Ltd.")]
    Andy_Lighting_Technology_Group_Ltd = 0x0078,
    [Description("Leyard Opto Electronics Co., Ltd.")]
    Leyard_Opto_Electronics_Co_Ltd = 0x0079,
    [Description("Equivalent")]
    Equivalent = 0x007A,
    [Description("alurays lighting technology GmbH")]
    alurays_lighting_technology_GmbH = 0x007B,
    [Description("Huizhou Desay Intelligent Technology Co., Ltd.")]
    Huizhou_Desay_Intelligent_Technology_Co_Ltd = 0x007C,
    [Description("JMS Pro Light")]
    JMS_Pro_Light = 0x007D,
    [Description("Stichting Hypar Collective")]
    Stichting_Hypar_Collective = 0x007E,
    [Description("Shenzhen AOTO Electronics Co., Ltd.")]
    Shenzhen_AOTO_Electronics_Co_Ltd = 0x0080,
    [Description("Pino Solutions")]
    Pino_Solutions = 0x0081,
    [Description("LKE Lasershowtechnik GmbH")]
    LKE_Lasershowtechnik_GmbH = 0x0082,
    [Description("Guangzhou Bright Moon Technology Co., Ltd.")]
    Guangzhou_Bright_Moon_Technology_Co_Ltd = 0x0083,
    [Description("LEDIXIS (Exalux brand)")]
    LEDIXIS_Exalux_brand = 0x0084,
    [Description("Guangzhou Nanshi Light Equipment Co., Ltd.")]
    Guangzhou_Nanshi_Light_Equipment_Co_Ltd = 0x0085,
    [Description("Intella System Co., Ltd.")]
    Intella_System_Co_Ltd = 0x0086,
    [Description("LMBD")]
    LMBD = 0x0087,
    [Description("Guangzhou YaFeng Optoelectronic Equipment Co., Ltd.")]
    Guangzhou_YaFeng_Optoelectronic_Equipment_Co_Ltd = 0x0088,
    [Description("Vulcan Lighting")]
    Vulcan_Lighting = 0x0089,
    [Description("Guangzhou Lees Electronics Co., Ltd.")]
    Guangzhou_Lees_Electronics_Co_Ltd = 0x008A,
    [Description("Opto Tech Corporation")]
    Opto_Tech_Corporation = 0x008B,
    [Description("LRX Lighting (Dwight Crane Ltd.)")]
    LRX_Lighting_Dwight_Crane_Ltd = 0x008C,
    [Description("Guangzhou Minghao Electronic Technology Co., Ltd.")]
    Guangzhou_Minghao_Electronic_Technology_Co_Ltd = 0x008D,
    [Description("Guangzhou Ao Mei Di Stage Lighting Equipment Co.,Ltd.")]
    Guangzhou_Ao_Mei_Di_Stage_Lighting_Equipment_Co_Ltd = 0x008E,
    [Description("Jiangmen Coolfish Technology Co., Ltd.")]
    Jiangmen_Coolfish_Technology_Co_Ltd = 0x008F,
    [Description("Cyclops Lighting")]
    Cyclops_Lighting = 0x0090,
    [Description("Guangzhou Shuozhi Optoelectronic Technology Co., Ltd. (Konelite)")]
    Guangzhou_Shuozhi_Optoelectronic_Technology_Co_Ltd_Konelite = 0x0091,
    [Description("digiLED (UK) Ltd.")]
    digiLED_UK_Ltd = 0x0092,
    [Description("Luminous Show Technology Ltd.")]
    Luminous_Show_Technology_Ltd = 0x0093,
    [Description("Joinmax Display Technology Co., Ltd.")]
    Joinmax_Display_Technology_Co_Ltd = 0x0094,
    [Description("Ningbo Jeg Lighting Tech Co., Ltd.")]
    Ningbo_Jeg_Lighting_Tech_Co_Ltd = 0x0095,
    [Description("SiChuan YuZhiWei Information Technology Lt., Co.")]
    SiChuan_YuZhiWei_Information_Technology_Lt_Co = 0x0096,
    [Description("AdvancedRay (Beijing) Science & Technology Industries Co., Ltd.")]
    AdvancedRay_Beijing_Science_and_Technology_Industries_Co_Ltd = 0x0097,
    [Description("Dedo Weigert Film GmbH")]
    Dedo_Weigert_Film_GmbH = 0x0098,
    [Description("Golden Sea Disco Light Manufacturer")]
    Golden_Sea_Disco_Light_Manufacturer = 0x009A,
    [Description("Guangzhou Jiawei Electronic Technology Co., Ltd.")]
    Guangzhou_Jiawei_Electronic_Technology_Co_Ltd = 0x009B,
    [Description("LuxBalance Lighting")]
    LuxBalance_Lighting = 0x009C,
    [Description("Guangzhou Flying Butterfly Stage Lighting Equipment Co., Ltd.")]
    Guangzhou_Flying_Butterfly_Stage_Lighting_Equipment_Co_Ltd = 0x009E,
    [Description("Inission Power SpA")]
    Inission_Power_SpA = 0x009F,
    [Description("Shenzhen Dicolor Optoelectronics Co., Ltd.")]
    Shenzhen_Dicolor_Optoelectronics_Co_Ltd = 0x00A0,
    [Description("Creative Lighting And Sound Systems Pty Ltd.")]
    Creative_Lighting_And_Sound_Systems = 0x00A1,
    [Description("EMP Designs Ltd.")]
    EMP_Designs_Ltd = 0x00A2,
    [Description("GuangZhou Huanshi Lighting Equipment Co., Limited")]
    GuangZhou_Huanshi_Lighting_Equipment_Co_Limited = 0x00A3,
    [Description("SAKMA Electronica Industrial S.A.U.")]
    SAKMA_Electronica_Industrial_SAU = 0x00A4,
    [Description("Delta Electronics, Inc.")]
    Delta_Electronics_Inc = 0x00A5,
    [Description("Sensation Lighting Technology Co., Ltd.")]
    Sensation_Lighting_Technology_Co_Ltd = 0x00A6,
    [Description("Syncronorm GmbH")]
    Syncronorm_GmbH = 0x00A7,
    [Description("Iwasaki Electric Co., Ltd.")]
    Iwasaki_Electric_Co_Ltd = 0x00A8,
    [Description("Richter Lighting Technologies GmbH")]
    Richter_Lighting_Technologies_GmbH = 0x00A9,
    [Description("Hangzhou Easun Technology Co., Ltd.")]
    Hangzhou_Easun_Technology_Co_Ltd = 0x00AA,
    [Description("MFX Asia Co., Ltd")]
    MFX_Asia_Co_Ltd = 0x00AB,
    [Description("ZhouChuang Industrial Co. Limited")]
    ZhouChuang_Industrial_Co_Limited = 0x00AC,
    [Description("ColorDeve Co. Limited")]
    ColorDeve_Co_Limited = 0x00AD,
    [Description("Vitrulux Ltd")]
    Vitrulux_Ltd = 0x00AE,
    [Description("NanoPLC LLC")]
    NanoPLC_LLC = 0x00AF,
    [Description("ARENA LUCI s.r.l.")]
    ARENA_LUCI_srl = 0x00B0,
    [Description("Guangzhou Omarte Lighting Co., Ltd.")]
    Guangzhou_Omarte_Lighting_Co_Ltd = 0x00B1,
    [Description("unonovesette srl")]
    unonovesette_srl = 0x00B2,
    [Description("LANTERN")]
    LANTERN = 0x00B3,
    [Description("Lumos Design")]
    Lumos_Design = 0x00B4,
    [Description("Suga koubou Co., Ltd.")]
    Suga_koubou_Co_Ltd = 0x00B5,
    [Description("DiGidot Technologies BV")]
    DiGidot_Technologies_BV = 0x00B6,
    [Description("Bron Elektronik AG")]
    Bron_Elektronik_AG = 0x00B7,
    [Description("Shenzhen Singba Light Technology Co., Ltd.")]
    Shenzhen_Singba_Light_Technology_Co_Ltd = 0x00B8,
    [Description("Guangzhou Baiyun District Sanjie Eletronic Stage Lighting Audio Equipment Factory")]
    Guangzhou_Baiyun_District_Sanjie_Eletronic_Stage_Lighting_Audio_Equipment_Factory = 0x00B9,
    [Description("LiteGear Inc.")]
    LiteGear_Inc = 0x00BA,
    [Description("Digital Lighting Engineering & Design, LLC")]
    Digital_Lighting_Engineering_and_Design_LLC = 0x00BB,
    [Description("Ambion GmbH (Ambrain)")]
    Ambion_GmbH_Ambrain = 0x00BC,
    [Description("numeo GmbH")]
    numeo_GmbH = 0x00BD,
    [Description("The Light Luminary for Cine and TV S.L. (VELVET LIGHT)")]
    The_Light_Luminary_for_Cine_and_TV_SL_VELVET_LIGHT = 0x00BE,
    [Description("LumiOS (GTR Industries)")]
    LumiOS_GTR_Industries = 0x00BF,
    [Description("Foshan Yinhe Lanjing Lighting & Electrical Co., Ltd.")]
    Foshan_Yinhe_Lanjing_Lighting_and_Electrical_Co_Ltd = 0x00C0,
    [Description("Jingchuang Water Technology")]
    Jingchuang_Water_Technology = 0x00C1,
    [Description("Ledogen")]
    Ledogen = 0x00C2,
    [Description("Xicato")]
    Xicato = 0x00C3,
    [Description("Guangzhou Dahe Electronic Technology Co. Ltd.")]
    Guangzhou_Dahe_Electronic_Technology_Co_Ltd = 0x00C4,
    [Description("DAGE Stage Lighting Master Co., Ltd.")]
    DAGE_Stage_Lighting_Master_Co_Ltd = 0x00C5,
    [Description("Guangzhou Lantian Electronic Technology Co., Ltd.")]
    Guangzhou_Lantian_Electronic_Technology_Co_Ltd = 0x00C6,
    [Description("THOR")]
    THOR = 0x00C7,
    [Description("Constell8 NV")]
    Constell8_NV = 0x00C8,
    [Description("Pangaea Technology")]
    Pangaea_Technology = 0x00C9,
    [Description("Embedded Power Tech B.V.")]
    Embedded_Power_Tech_BV = 0x00EE,
    [Description("St. Anne Engineering GmbH")]
    St_Anne_Engineering_GmbH = 0x0101,
    [Description("Bortis Elektronik")]
    Bortis_Elektronik = 0x0102,
    [Description("Fontana Technologies")]
    Fontana_Technologies = 0x0103,
    [Description("Blizzard Lighting, LLC")]
    Blizzard_Lighting_LLC = 0x0104,
    [Description("LIGHTHOW (SHANGHAI) Ltd.")]
    LIGHTHOW_SHANGHAI_Ltd = 0x0105,
    [Description("A.L.A. Equipment Company Ltd.")]
    ALA_Equipment_Company_Ltd = 0x0106,
    [Description("Inventronics (Hangzhou), Inc.")]
    Inventronics = 0x0107,
    [Description("Haya Lighting Equipment Limited")]
    Haya_Lighting_Equipment_Limited = 0x0108,
    [Description("V-Productions")]
    V_Productions = 0x0109,
    [Description("Elektralite")]
    Elektralite = 0x010A,
    [Description("DesignLED Technology (HK) Co., Ltd.")]
    DesignLED_Technology_HK_Co_Ltd = 0x010B,
    [Description("SES (Entertainment Services) Ltd.")]
    SES_Entertainment_Services_Ltd = 0x010C,
    [Description("Lumos / DMLite")]
    Lumos_DMLite = 0x010D,
    [Description("Guangzhou ATON Lighting Technology Co.,Ltd")]
    Guangzhou_ATON_Lighting_Technology_Co_Ltd = 0x010E,
    [Description("Saco Technologies Inc.")]
    Saco_Technologies_Inc = 0x010F,
    [Description("APF S.r.l.")]
    APF_Srl = 0x0110,
    [Description("Radig Hard & Software")]
    Radig_Hard_and_Software = 0x0111,
    [Description("RGB Lighting Equipment Co., Ltd.")]
    RGB_Lighting_Equipment_Co_Ltd = 0x0112,
    [Description("Airstar SAS")]
    Airstar_SAS = 0x0113,
    [Description("BSL Lighting")]
    BSL_Lighting = 0x0114,
    [Description("Kontrolcla Show Control S.L.")]
    Kontrolcla_Show_Control_SL = 0x0115,
    [Description("SmoothLUX B.V.")]
    SmoothLUX_BV = 0x0116,
    [Description("AD Toyo Lighting (Guangzhou) Co.,Ltd")]
    AD_Toyo_Lighting_Guangzhou_Co_Ltd = 0x0117,
    [Description("Vello Light Co., Ltd.")]
    Vello_Light_Co_Ltd = 0x0118,
    [Description("Peter Schneyder Design Management GmbH")]
    Peter_Schneyder_Design_Management_GmbH = 0x0119,
    [Description("Guangzhou Hotion Technology Co., Ltd.")]
    Guangzhou_Hotion_Technology_Co_Ltd = 0x011A,
    [Description("Jumptronic GmbH")]
    Jumptronic_GmbH = 0x011B,
    [Description("Letong Electronic (Guangzhou) Co., Ltd.")]
    Letong_Electronic_Guangzhou_Co_Ltd = 0x011C,
    [Description("Yangzhou Zhituo Lighting Vision Technology Co., Ltd.")]
    Yangzhou_Zhituo_Lighting_Vision_Technology_Co_Ltd = 0x011D,
    [Description("Master LED")]
    Master_LED = 0x011E,
    [Description("STF s.r.l.")]
    STF_srl = 0x011F,
    [Description("Brendan White")]
    Brendan_White = 0x0132,
    [Description("KW-Veranstaltungstechnik")]
    KW_Veranstaltungstechnik = 0x0144,
    [Description("LGR")]
    LGR = 0x016C,
    [Description("Hive Lighting")]
    Hive_Lighting = 0x016D,
    [Description("Artled Technology Corp.")]
    Artled_Technology_Corp = 0x016E,
    [Description("SQD Lighting Co. Ltd")]
    SQD_Lighting_Co_Ltd = 0x016F,
    [Description("Guangzhou YiCheng Light Industry Ltd.")]
    Guangzhou_YiCheng_Light_Industry_Ltd = 0x018F,
    [Description("Wizlogics Co., Ltd.")]
    Wizlogics_Co_Ltd = 0x0190,
    [Description("Sycra Technologies")]
    Sycra_Technologies = 0x0191,
    [Description("Metro Marine LLC")]
    Metro_Marine_LLC = 0x0192,
    [Description("DMF Lighting")]
    DMF_Lighting = 0x0193,
    [Description("Ocean LED Marine Ltd.")]
    Ocean_LED_Marine_Ltd = 0x0199,
    [Description("TwoGain Electronics")]
    TwoGain_Electronics = 0x019A,
    [Description("ElectroTAS Soluciones Profesionales")]
    ElectroTAS_Soluciones_Profesionales = 0x019B,
    [Description("Ningbo Snappy Optoelectronics Co., Ltd.")]
    Ningbo_Snappy_Optoelectronics_Co_Ltd = 0x019C,
    [Description("DaisaLed Ltd.")]
    DaisaLed_Ltd = 0x019F,
    [Description("Light With LED")]
    Light_With_LED = 0x01A0,
    [Description("Yuesheng Stage Light Limited")]
    Yuesheng_Stage_Light_Limited = 0x01A1,
    [Description("Art Lighting Production, s.r.o.")]
    Art_Lighting_Production_sro = 0x01A2,
    [Description("Dongguan Yongya Technology Co., Ltd")]
    Dongguan_Yongya_Technology_Co_Ltd = 0x01A3,
    [Description("Custom Effects LED Solutions Inc.")]
    Custom_Effects_LED_Solutions_Inc = 0x01A4,
    [Description("MJ Lighting Co., Ltd.")]
    MJ_Lighting_Co_Ltd = 0x01A5,
    [Description("Hengmei Lighting Technology Co., Ltd.")]
    Hengmei_Lighting_Technology_Co_Ltd = 0x01A6,
    [Description("ZongDa Photoelectricity Science and Technology Co., Ltd.")]
    ZongDa_Photoelectricity_Science_and_Technology_Co_Ltd = 0x01A8,
    [Description("Shenzhen Uniview LED Ltd. Co.")]
    Shenzhen_Uniview_LED_Ltd_Co = 0x01A9,
    [Description("Videndum Production Solutions Inc. (Litepanels)")]
    Videndum_Production_Solutions = 0x01AA,
    [Description("Shanghai Euchips Industrial Co., Ltd.")]
    Shanghai_Euchips_Industrial_Co_Ltd = 0x01AB,
    [Description("DongGuan Phcistar Optoelectronics Technology Co., Ltd.")]
    DongGuan_Phcistar_Optoelectronics_Technology_Co_Ltd = 0x01AC,
    [Description("Hunan Minghe Opto Tech Co., Ltd.")]
    Hunan_Minghe_Opto_Tech_Co_Ltd = 0x01AF,
    [Description("Lightcare A/S")]
    Lightcare_AS = 0x01B1,
    [Description("DJSI Schinstad ANS (Northern Light)")]
    DJSI_Schinstad_ANS_Northern_Light = 0x01B2,
    [Description("Ricardo Dias")]
    Ricardo_Dias = 0x01B3,
    [Description("Inventeq B.V.")]
    Inventeq_BV = 0x01B4,
    [Description("Beijing Soft Rock Technology Development Co., Ltd.")]
    Beijing_Soft_Rock_Technology_Development_Co_Ltd = 0x01B5,
    [Description("BEN-RI Electronica S.A.")]
    BEN_RI_Electronica_SA = 0x01BE,
    [Description("SCHIEDERWERK GmbH")]
    SCHIEDERWERK_GmbH = 0x01C7,
    [Description("Guangzhou JINLIN Stage Lighting Equipment Co., Ltd.")]
    Guangzhou_JINLIN_Stage_Lighting_Equipment_Co_Ltd = 0x01C8,
    [Description("ALPHA LITE Inc.")]
    ALPHA_LITE_Inc = 0x01C9,
    [Description("CASCADE s.a.s.")]
    CASCADE_sas = 0x01CA,
    [Description("ILT Italy SRL")]
    ILT_Italy_SRL = 0x01CB,
    [Description("Portman Custom Lights")]
    Portman_Custom_Lights = 0x01CC,
    [Description("Compulite Systems (2000) LTD")]
    Compulite_Systems_2000_LTD = 0x01CD,
    [Description("Railiks Enterprises")]
    Railiks_Enterprises = 0x01CE,
    [Description("SRM Technik GmbH")]
    SRM_Technik_GmbH = 0x01CF,
    [Description("Shanghai Semping Electronics Co., Ltd.")]
    Shanghai_Semping_Electronics_Co_Ltd = 0x01D0,
    [Description("Yarilo Pro")]
    Yarilo_Pro = 0x01D1,
    [Description("GIP Innovation Tools GmbH")]
    GIP_Innovation_Tools_GmbH = 0x01D2,
    [Description("JSC Aksera")]
    JSC_Aksera = 0x01D3,
    [Description("x-labs")]
    x_labs = 0x01D4,
    [Description("Shenzhen Liantronics Co., Ltd")]
    Shenzhen_Liantronics_Co_Ltd = 0x01D5,
    [Description("Argent Data Systems, Inc.")]
    Argent_Data_Systems_Inc = 0x01D6,
    [Description("LIMEDIA")]
    LIMEDIA = 0x01D7,
    [Description("Daniel Large Lighting")]
    Daniel_Large_Lighting = 0x01D8,
    [Description("Lightronics Inc.")]
    Lightronics_Inc = 0x01D9,
    [Description("Guangzhou Daisy Electronic Technology Co., Ltd.")]
    Guangzhou_Daisy_Electronic_Technology_Co_Ltd = 0x01DA,
    [Description("Logen Ltd.")]
    Logen_Ltd = 0x01DB,
    [Description("LED Linear GmbH")]
    LED_Linear_GmbH = 0x01DC,
    [Description("Photonia srl")]
    Photonia_srl = 0x01DD,
    [Description("Guangzhou Baiyun Xinxiang Lighting Equipment Factory (XPRO LIGHT)")]
    Guangzhou_Baiyun_Xinxiang_Lighting_Equipment_Factory_XPRO_LIGHT = 0x01DE,
    [Description("GuangZhou Dream Lighting Equipment Co., Ltd.")]
    GuangZhou_Dream_Lighting_Equipment_Co_Ltd = 0x01DF,
    [Description("IBN Labs Ltd.")]
    IBN_Labs_Ltd = 0x01E0,
    [Description("F111 Studio Design")]
    F111_Studio_Design = 0x01F2,
    [Description("Lighting Infusion LLC")]
    Lighting_Infusion_LLC = 0x0200,
    [Description("Blinkinlabs, LLC")]
    Blinkinlabs_LLC = 0x0201,
    [Description("Paul Heuts")]
    Paul_Heuts = 0x0202,
    [Description("Artemide S.p.A")]
    Artemide_SpA = 0x0203,
    [Description("LIGHTLINE Lasertechnik GmbH")]
    LIGHTLINE_Lasertechnik_GmbH = 0x0204,
    [Description("SmartShow UK")]
    SmartShow_UK = 0x0205,
    [Description("Studio Due Light S.r.l.")]
    Studio_Due_Light_Srl = 0x0206,
    [Description("SILL LIGHTS GmbH")]
    SILL_LIGHTS_GmbH = 0x0207,
    [Description("Shenzhen Yuming Vision Technology Co., Ltd.")]
    Shenzhen_Yuming_Vision_Technology_Co_Ltd = 0x0208,
    [Description("ER Productions")]
    ER_Productions = 0x0209,
    [Description("Seebacher GmbH")]
    Seebacher_GmbH = 0x020A,
    [Description("Leksa Lighting Technologies Pvt. Ltd.")]
    Leksa_Lighting_Technologies_Pvt_Ltd = 0x0210,
    [Description("Arkaos S.A.")]
    Arkaos_SA = 0x0211,
    [Description("Frame The Space (FTSLED)")]
    Frame_The_Space_FTSLED = 0x0212,
    [Description("Huizhou visionX Technology Co., Ltd.")]
    Huizhou_visionX_Technology_Co_Ltd = 0x0213,
    [Description("Impactrum")]
    Impactrum = 0x0214,
    [Description("WizzuLED by Scooon")]
    WizzuLED_by_Scooon = 0x021A,
    [Description("ShenZhen Focus Vision Intelligent System Co., Ltd.")]
    ShenZhen_Focus_Vision_Intelligent_System_Co_Ltd = 0x0223,
    [Description("Vanguard LED Displays")]
    Vanguard_LED_Displays = 0x0224,
    [Description("Northern Lights Electronic Design, LLC")]
    Northern_Lights_Electronic_Design_LLC = 0x0225,
    [Description("Company 235, LLC")]
    Company_235_LLC = 0x0235,
    [Description("Jem Manufacturing Ltd")]
    Jem_Manufacturing_Ltd = 0x0238,
    [Description("ABLELITE INTERNATIONAL")]
    ABLELITE_INTERNATIONAL = 0x0242,
    [Description("FBFX Ltd")]
    FBFX_Ltd = 0x024C,
    [Description("Imlight-Showtechnic")]
    Imlight_Showtechnic = 0x025B,
    [Description("Acuity Brands Lighting Inc.")]
    Acuity_Brands_Lighting_Inc = 0x026F,
    [Description("Arrigo Lighting")]
    Arrigo_Lighting = 0x0280,
    [Description("RMLX")]
    RMLX = 0x0286,
    [Description("GRE Alpha Electronics Ltd.")]
    GRE_Alpha_Electronics_Ltd = 0x028F,
    [Description("Phazed Logik")]
    Phazed_Logik = 0x0297,
    [Description("LLC Likhoslavl Plant of Lighting Engineering (Svetotehnika)")]
    LLC_Likhoslavl_Plant_of_Lighting_Engineering_Svetotehnika = 0x02A0,
    [Description("LLC Moscow Experimental Lighting Plant (TeleMechanic)")]
    LLC_Moscow_Experimental_Lighting_Plant_TeleMechanic = 0x02A1,
    [Description("OJSC Kadoshkinsky electrotechnical")]
    OJSC_Kadoshkinsky_electrotechnical = 0x02A2,
    [Description("Big Bang Lightning (KLSTR)")]
    Big_Bang_Lightning = 0x02A3,
    [Description("McNicoll Entertainment Systems")]
    McNicoll_Entertainment_Systems = 0x02A4,
    [Description("Jinnax Opto Technology Co., Ltd.")]
    Jinnax_Opto_Technology_Co_Ltd = 0x02AA,
    [Description("Rift Labs")]
    Rift_Labs = 0x02AB,
    [Description("PSL Electronik Sanayi ve Ticaret A.S.")]
    PSL_Electronik_Sanayi_ve_Ticaret_AS = 0x02AC,
    [Description("SAVI Controls LLC")]
    SAVI_Controls_LLC = 0x02AD,
    [Description("Tea Engineering Ltd.")]
    Tea_Engineering_Ltd = 0x02AE,
    [Description("JMAZ Group, Inc.")]
    JMAZ_Group_Inc = 0x02AF,
    [Description("DMXControl-Projects e.V.")]
    DMXControlProjects_eV = 0x02B0,
    [Description("Global Design Solutions Korea")]
    Global_Design_Solutions_Korea = 0x02B1,
    [Description("Guangzhou Harbinger Co., Ltd.")]
    Guangzhou_Harbinger_Co_Ltd = 0x02B2,
    [Description("Chainzone Technology (Foshan) Co., Ltd.")]
    Chainzone_Technology_Foshan_Co_Ltd = 0x02BA,
    [Description("PXP Technology")]
    PXP_Technology = 0x02BC,
    [Description("RE-Engineering")]
    RE_Engineering = 0x02BD,
    [Description("Growflux LLC")]
    Growflux_LLC = 0x02C8,
    [Description("Theatrixx Technologies")]
    Theatrixx_Technologies = 0x02C9,
    [Description("Acclaim Lighting")]
    Acclaim_Lighting = 0x02CA,
    [Description("GVA Lighting, Inc.")]
    GVA_Lighting_Inc = 0x02CB,
    [Description("Brightix")]
    Brightix = 0x02CC,
    [Description("Winona Lighting")]
    Winona_Lighting = 0x02D0,
    [Description("Hoffmeister Leuchten GmbH")]
    Hoffmeister_Leuchten_GmbH = 0x02D1,
    [Description("Tait Towers Manufacturing Inc.")]
    Tait_Towers_Manufacturing_Inc = 0x02E1,
    [Description("CLF Lighting BV.")]
    CLF_Lighting_BV = 0x02E2,
    [Description("d3 Technologies Ltd.")]
    d3_Technologies_Ltd = 0x02EA,
    [Description("Amolvin Research & Development Lab.")]
    Amolvin_Research_and_Development_Lab = 0x02EB,
    [Description("Lutron Electronics")]
    Lutron_Electronics = 0x02EC,
    [Description("OpenLX SP Ltd.")]
    OpenLX_SP_Ltd = 0x02ED,
    [Description("Firma GUTKOWSKI - Gutkowski Jan")]
    Firma_GUTKOWSKI_Gutkowski_Jan = 0x02EE,
    [Description("ABLETECH Co., Ltd.")]
    ABLETECH_Co_Ltd = 0x02EF,
    [Description("iColor LED Shenzhen Co., Ltd.")]
    iColor_LED_Shenzhen_Co_Ltd = 0x02F0,
    [Description("Lichtmanufaktur Berlin GmbH")]
    Lichtmanufaktur_Berlin_GmbH = 0x02F1,
    [Description("L8 LLC")]
    L8_LLC = 0x02FE,
    [Description("Guangzhou Eway Stage Equipment Technology Co., Ltd.")]
    Guangzhou_Eway_Stage_Equipment_Technology_Co_Ltd = 0x02FF,
    [Description("Swefog Technology Group AB")]
    Swefog_Technology_Group_AB = 0x0302,
    [Description("Shanghai Moons' Automation Control Co., Ltd")]
    Shanghai_Moons_Automation_Control_Co_Ltd = 0x0303,
    [Description("DiCon Fiberoptics, Inc.")]
    DiCon_Fiberoptics_Inc = 0x0305,
    [Description("feno GmbH")]
    feno_GmbH = 0x0306,
    [Description("Ledium Kft.")]
    Ledium_Kft = 0x0307,
    [Description("ImageCue LLC")]
    ImageCue_LLC = 0x0308,
    [Description("Shenzhen Colordreamer Tech Ltd.")]
    Shenzhen_Colordreamer_Tech_Ltd = 0x030A,
    [Description("Guangzhou Wanrui Stage Light Equipment Co., Ltd.")]
    Guangzhou_Wanrui_Stage_Light_Equipment_Co_Ltd = 0x030B,
    [Description("EK INC (formerly Guangzhou Litewise Lighting Equipments Co., Ltd.)")]
    EK_INC = 0x030F,
    [Description("Guangzhou PUGUANG Electronic Technology Co., Ltd.")]
    Guangzhou_PUGUANG_Electronic_Technology_Co_Ltd = 0x0311,
    [Description("Guangzhou Xingkong Studio Lighting Co., Ltd.")]
    Guangzhou_Xingkong_Studio_Lighting_Co_Ltd = 0x0312,
    [Description("Carallon Ltd.")]
    Carallon_Ltd = 0x032C,
    [Description("Lux Lumen")]
    Lux_Lumen = 0x033A,
    [Description("Rosstech Signals Inc.")]
    Rosstech_Signals_Inc = 0x034B,
    [Description("STOD")]
    STOD = 0x035C,
    [Description("REMANA")]
    REMANA = 0x0368,
    [Description("INACKS")]
    INACKS = 0x0372,
    [Description("KASUGA")]
    KASUGA = 0x0378,
    [Description("Strich Labs")]
    Strich_Labs = 0x038F,
    [Description("Alcorn McBride Inc.")]
    Alcorn_McBride_Inc = 0x0391,
    [Description("i2Systems")]
    i2Systems = 0x0393,
    [Description("Prism Projection")]
    Prism_Projection = 0x0394,
    [Description("Lightforce Lasertechnik")]
    Lightforce_Lasertechnik = 0x039B,
    [Description("INAREX INC.")]
    INAREX_INC = 0x03A1,
    [Description("licht.team")]
    licht_team = 0x03A2,
    [Description("MITKOM")]
    MITKOM = 0x03A3,
    [Description("ARTFOX")]
    ARTFOX = 0x03A8,
    [Description("AIGA Electronic (GuangZhou) Co., Ltd.")]
    AIGA_Electronic_GuangZhou_Co_Ltd = 0x03AA,
    [Description("ABMICROLONDON")]
    ABMICROLONDON = 0x03AB,
    [Description("VLITES")]
    VLITES = 0x03AE,
    [Description("NYSOFT")]
    NYSOFT = 0x03C6,
    [Description("MVI LLC")]
    MVI_LLC = 0x03CE,
    [Description("eX Systems")]
    eX_Systems = 0x03D5,
    [Description("i-Lumen")]
    i_Lumen = 0x03D6,
    [Description("QST LED")]
    QST_LED = 0x03DA,
    [Description("Acson")]
    Acson = 0x03E8,
    [Description("jpbaye.de")]
    jpbaye_de = 0x03F0,
    [Description("ART-DMX")]
    ART_DMX = 0x03FA,
    [Description("Guangzhou DWM Lighting Co.,Ltd")]
    Guangzhou_DWM_Lighting_Co_Ltd = 0x03FD,
    [Description("Exato")]
    Exato = 0x0402,
    [Description("Luminxa")]
    Luminxa = 0x0404,
    [Description("Optoma Corporation")]
    Optoma_Corporation = 0x040E,
    [Description("SoundSwitch")]
    SoundSwitch = 0x0411,
    [Description("D's DMX")]
    Ds_DMX = 0x0412,
    [Description("IMLIGHT")]
    IMLIGHT = 0x041C,
    [Description("FLUX ECLAIRAGE")]
    FLUX_ECLAIRAGE = 0x0424,
    [Description("ITSTECH")]
    ITSTECH = 0x0428,
    [Description("BOE MLED Technology Co., Ltd")]
    BOE_MLED_Technology_Co_Ltd = 0x0430,
    [Description("CHRONIX")]
    CHRONIX = 0x0436,
    [Description("Volux Lighting")]
    Volux_Lighting = 0x043C,
    [Description("Guangzhou VAS Lighting Co., Ltd.")]
    Guangzhou_VAS_Lighting_Co_Ltd = 0x0440,
    [Description("Ben Peoples Industries, LLC")]
    Ben_Peoples_Industries_LLC = 0x044E,
    [Description("B2 Co., Ltd.")]
    B2_Co_Ltd = 0x044F,
    [Description("Lamp & Pencil")]
    Lamp_and_Pencil = 0x0455,
    [Description("LedsGo")]
    LedsGo = 0x047C,
    [Description("TEK-LITE")]
    TEK_LITE = 0x047E,
    [Description("ASUSTeK Computer Inc.")]
    ASUSTeK_Computer_Inc = 0x0480,
    [Description("LANZ (CZ) Lighting Ltd")]
    LANZ_CZ_Lighting_Ltd = 0x0486,
    [Description("Krisledz Pte. Ltd.")]
    Krisledz_Pte_Ltd = 0x048E,
    [Description("Grand Canyon LED Lighting System (Suzhou) Co., Ltd.")]
    Grand_Canyon_LED_Lighting_System_Suzhou_Co_Ltd = 0x048F,
    [Description("MEB Veranstaltungstechnik GmbH")]
    MEB_Veranstaltungstechnik_GmbH = 0x04A6,
    [Description("Edward J. Keefe Jr.")]
    Edward_J_Keefe_Jr = 0x04A9,
    [Description("Shenzhen Meiyad Optoelectronics Co., Ltd")]
    Shenzhen_Meiyad_Optoelectronics_Co_Ltd = 0x04B2,
    [Description("SKT Inc.")]
    SKT_Inc = 0x04B4,
    [Description("Major")]
    Major = 0x04B5,
    [Description("IntiLED")]
    IntiLED = 0x04B6,
    [Description("Guangzhou Hongcai Stage Equipment Co., Ltd.")]
    Guangzhou_Hongcai_Stage_Equipment_Co_Ltd = 0x04B8,
    [Description("NOLO SAS")]
    NOLO_SAS = 0x04BE,
    [Description("Ephesus Lighting, Inc.")]
    Ephesus_Lighting_Inc = 0x04C4,
    [Description("RT-DMX")]
    RT_DMX = 0x04CA,
    [Description("Yubang Ruiying (Zhongshan) Electronics Co., LTD")]
    Yubang_Ruiying_Zhongshan_Electronics_Co_LTD = 0x04CC,
    [Description("Quisda")]
    Quisda = 0x04CE,
    [Description("DMXCube")]
    DMXCube = 0x04D0,
    [Description("Kessil")]
    Kessil = 0x04D6,
    [Description("Targetti Sankey Spa")]
    Targetti_Sankey_Spa = 0x04D7,
    [Description("Guangzhou Hong Yuan Electronic Technology Co., LTD.")]
    Guangzhou_Hong_Yuan_Electronic_Technology_Co_LTD = 0x04D8,
    [Description("Modern Stage Service Projects")]
    Modern_Stage_Service_Projects = 0x04DC,
    [Description("Topstriving Photoelectricity Technology Co., Ltd.")]
    Topstriving_Photoelectricity_Technology_Co_Ltd = 0x04DD,
    [Description("Enzo Dubocage")]
    Enzo_Dubocage = 0x04DE,
    [Description("TOKI CORPORATION")]
    TOKI_CORPORATION = 0x04E2,
    [Description("Kelvix")]
    Kelvix = 0x04E6,
    [Description("Promin")]
    Promin = 0x04EA,
    [Description("Tivoli Lighting")]
    Tivoli_Lighting = 0x04EE,
    [Description("SIGMA NET")]
    SIGMA_NET = 0x04F0,
    [Description("Zeraus")]
    Zeraus = 0x04F4,
    [Description("Syncrolite LLC")]
    Syncrolite_LLC = 0x04FC,
    [Description("MYHP Limited")]
    MYHP_Limited = 0x0504,
    [Description("ChamSys Ltd.")]
    ChamSys_Ltd = 0x050A,
    [Description("Ambitsel, Inc.")]
    Ambitsel_Inc = 0x051C,
    [Description("ANLC Ltd")]
    ANLC_Ltd = 0x0520,
    [Description("OSRAM")]
    OSRAM = 0x0529,
    [Description("DELTACAST")]
    DELTACAST = 0x052A,
    [Description("tarm AG")]
    tarm_AG = 0x0536,
    [Description("TERMINAL-COM")]
    TERMINAL_COM = 0x0537,
    [Description("EverBrighten Co., Ltd.")]
    EverBrighten_Co_Ltd = 0x0540,
    [Description("Pyrotechnics Management, Inc. (PMI)")]
    Pyrotechnics_Management_Inc_PMI = 0x0550,
    [Description("Maresch Electronics")]
    Maresch_Electronics = 0x0555,
    [Description("RAYSYS")]
    RAYSYS = 0x0556,
    [Description("PRO-SOLUTIONS")]
    PRO_SOLUTIONS = 0x055F,
    [Description("VingtQuatreVolts")]
    VingtQuatreVolts = 0x0560,
    [Description("IDE Corporation")]
    IDE_Corporation = 0x0568,
    [Description("COSMOLIGHT SRL")]
    COSMOLIGHT_SRL = 0x056B,
    [Description("Lumascape Lighting Industries")]
    Lumascape_Lighting_Industries = 0x056C,
    [Description("JIAXING XINHUALI LIGHTING & SOUNDING CO., LTD.")]
    JIAXING_XINHUALI_LIGHTING_and_SOUNDING_CO_LTD = 0x0573,
    [Description("Eleqta Technologies Private Limited")]
    Eleqta_Technologies_Private_Limited = 0x0576,
    [Description("RVE S.A.S.")]
    RVE_SAS = 0x057A,
    [Description("Innovation LED Limited")]
    Innovation_LED_Limited = 0x0580,
    [Description("Jack LINE")]
    Jack_LINE = 0x0582,
    [Description("K 5600, Inc.")]
    K_5600_Inc = 0x0586,
    [Description("GuangZhou XiangMing Light Limited")]
    GuangZhou_XiangMing_Light_Limited = 0x0588,
    [Description("MIRAGE B.V.")]
    MIRAGE_BV = 0x0592,
    [Description("ReveLux")]
    ReveLux = 0x0596,
    [Description("Stage Smarts AB")]
    Stage_Smarts_AB = 0x05A0,
    [Description("IMMOLAS")]
    IMMOLAS = 0x05A4,
    [Description("Owl Labs")]
    Owl_Labs = 0x05A8,
    [Description("Shenzhen Lesan Lighting Co., Ltd.")]
    Shenzhen_Lesan_Lighting_Co_Ltd = 0x05AB,
    [Description("PRstage")]
    PRstage = 0x05AC,
    [Description("GUANGZHOU SIGWON ELECTRONICS CO., LTD")]
    GUANGZHOU_SIGWON_ELECTRONICS_CO_LTD = 0x05AF,
    [Description("Turkowski GmbH")]
    Turkowski_GmbH = 0x05B5,
    [Description("Seismiq")]
    Seismiq = 0x05B6,
    [Description("CantoUSA")]
    CantoUSA = 0x05BC,
    [Description("Vertigo")]
    Vertigo = 0x05C0,
    [Description("SHADOW LLC")]
    SHADOW_LLC = 0x05C2,
    [Description("Brighten Technology Development Co., Ltd.")]
    Brighten_Technology_Development_Co_Ltd = 0x05CF,
    [Description("DENSOKOGEI")]
    DENSOKOGEI = 0x05D0,
    [Description("D-LED Illumination Technologies Ltd.")]
    D_LED_Illumination_Technologies_Ltd = 0x05D3,
    [Description("SHOWVEN Technologies Co., Ltd.")]
    SHOWVEN_Technologies_Co_Ltd = 0x05D4,
    [Description("Spacyal")]
    Spacyal = 0x05DA,
    [Description("LANDRASOFT")]
    LANDRASOFT = 0x05DC,
    [Description("esp_dmx")]
    esp_dmx = 0x05E0,
    [Description("KORRO PLUS")]
    KORRO_PLUS = 0x05E2,
    [Description("Snap One")]
    Snap_One = 0x05E8,
    [Description("GUANGZHOU BO WEI TE LIGHTING CO.LTD")]
    GUANGZHOU_BO_WEI_TE_LIGHTING_CO_LTD = 0x05EB,
    [Description("Guangzhou Chai Yi Light Co., Ltd.")]
    Guangzhou_Chai_Yi_Light_Co_Ltd = 0x05EF,
    [Description("O'Light")]
    OLight = 0x05F2,
    [Description("Otiru Oy")]
    Otiru_Oy = 0x05F6,
    [Description("Immersive Design Studios Inc.")]
    Immersive_Design_Studios_Inc = 0x05F7,
    [Description("ARTOMATION")]
    ARTOMATION = 0x05FC,
    [Description("I MAS D ELECTRONICS")]
    I_MAS_D_ELECTRONICS = 0x05FF,
    [Description("TELMIC Neo")]
    TELMIC_Neo = 0x0600,
    [Description("Guangzhou Jinhong Stage Lighting Equipment.Co.,ltd")]
    Guangzhou_Jinhong_Stage_Lighting_Equipment_Co_ltd = 0x0602,
    [Description("Guangzhou YiGuang Stage Lighting Co., Ltd.")]
    Guangzhou_YiGuang_Stage_Lighting_Co_Ltd = 0x0606,
    [Description("Diginet Control Systems Pty Ltd")]
    Diginet_Control_Systems_Pty_Ltd = 0x0609,
    [Description("Kindwin Opto Electronic (ShenZhen) Co. Ltd")]
    Kindwin_Opto_Electronic_ShenZhen_Co_Ltd = 0x060A,
    [Description("Lighting Science Group (formerly LED Effects, Inc.)")]
    Lighting_Science_Group = 0x060B,
    [Description("HANIL TNC CO.,LTD")]
    HANIL_TNC_CO_LTD = 0x060D,
    [Description("ILLUMINATE")]
    ILLUMINATE = 0x060F,
    [Description("MODE China")]
    MODE_China = 0x0611,
    [Description("Master FX")]
    Master_FX = 0x0614,
    [Description("LEDRAYS INC")]
    LEDRAYS_INC = 0x061C,
    [Description("Lupo SRL")]
    Lupo_SRL = 0x0622,
    [Description("JAS LIGHTING & SOUND CO., LTD.")]
    JAS_LIGHTING_and_SOUND_CO_LTD = 0x0623,
    [Description("S4 Lights")]
    S4_Lights = 0x0624,
    [Description("ERP Power")]
    ERP_Power = 0x0628,
    [Description("LEDstructures")]
    LEDstructures = 0x062A,
    [Description("CKC Lighting Co., Ltd.")]
    CKC_Lighting_Co_Ltd = 0x062B,
    [Description("AK PRO LIGHTING CO.,LTD.")]
    AK_PRO_LIGHTING_CO_LTD = 0x0631,
    [Description("ROLITECH LIMITED")]
    ROLITECH_LIMITED = 0x0638,
    [Description("AVM Belgium BVBA")]
    AVM_Belgium_BVBA = 0x063A,
    [Description("LaserNet")]
    LaserNet = 0x063C,
    [Description("RavLight")]
    RavLight = 0x0642,
    [Description("COLEDER DISPLAY CO., LTD.")]
    COLEDER_DISPLAY_CO_LTD = 0x0644,
    [Description("MATSUMURA ELECTRIC MFG. CO. , LTD.")]
    MATSUMURA_ELECTRIC_MFG_CO_LTD = 0x0645,
    [Description("RZ LIGHTING CO., LTD")]
    RZ_LIGHTING_CO_LTD = 0x064A,
    [Description("KXD LIGHTING CO., LIMITED")]
    KXD_LIGHTING_CO_LIMITED = 0x064D,
    [Description("My Method")]
    My_Method = 0x064E,
    [Description("RDC, Inc. d.b.a. LynTec")]
    RDC_Inc_dba_LynTec = 0x0650,
    [Description("Bretgeld Engineering GmbH")]
    Bretgeld_Engineering_GmbH = 0x0652,
    [Description("USAI, LLC")]
    USAI_LLC = 0x0653,
    [Description("HUNAN XIANG CAIXU FILM AND TELEVISION CULTURE CO.LTD")]
    HUNAN_XIANG_CAIXU_FILM_AND_TELEVISION_CULTURE_CO_LTD = 0x0654,
    [Description("WELEDIT, LDA")]
    WELEDIT_LDA = 0x0656,
    [Description("AZCOLOR LITE CO., LIMITED")]
    AZCOLOR_LITE_CO_LIMITED = 0x0658,
    [Description("OFilms")]
    OFilms = 0x065E,
    [Description("QSTECH CO.,LTD")]
    QSTECH_CO_LTD = 0x0660,
    [Description("Motion FX")]
    Motion_FX = 0x0668,
    [Description("AVANT-GARDE DE STUDIO FZ LLC")]
    AVANT_GARDE_DE_STUDIO_FZ_LLC = 0x066B,
    [Description("GUANGZHOU CY LIGHTING EQUIPMENT CO.,LTD")]
    GUANGZHOU_CY_LIGHTING_EQUIPMENT_CO_LTD = 0x066F,
    [Description("Raylogic Control systems Pvt Ltd.")]
    Raylogic_Control_systems_Pvt_Ltd = 0x0674,
    [Description("Inster Co, Ltd")]
    Inster_Co_Ltd = 0x067A,
    [Description("LOTRONIC SA")]
    LOTRONIC_SA = 0x067C,
    [Description("Beijing Ming Rui Lighting Technology Co., Ltd.")]
    Beijing_Ming_Rui_Lighting_Technology_Co_Ltd = 0x0682,
    [Description("LEDART LLC")]
    LEDART_LLC = 0x0684,
    [Description("IBL/ESD-Datentechnik GmbH")]
    IBL_ESD_Datentechnik_GmbH = 0x0685,
    [Description("INSMARINE LLC")]
    INSMARINE_LLC = 0x0687,
    [Description("LUCIDISCENA")]
    LUCIDISCENA = 0x0688,
    [Description("GUANGDONG DONE POWER TECHNOLOGY CO")]
    GUANGDONG_DONE_POWER_TECHNOLOGY_CO = 0x0689,
    [Description("Hitmusic SAS")]
    Hitmusic_SAS = 0x068C,
    [Description("GUANGZHOU TEANMA STAGE LIGHTING FACTORY")]
    GUANGZHOU_TEANMA_STAGE_LIGHTING_FACTORY = 0x068E,
    [Description("LEDEC GROUP LIMITED")]
    LEDEC_GROUP_LIMITED = 0x068F,
    [Description("Matthias Gebauer")]
    Matthias_Gebauer = 0x0690,
    [Description("INNOVA NEX TECHNOLOGY, S.L.")]
    INNOVA_NEX_TECHNOLOGY_SL = 0x0691,
    [Description("TORO SYSTEM")]
    TORO_SYSTEM = 0x0692,
    [Description("SHENZHEN HOION LIGHTING CO.,LTD")]
    SHENZHEN_HOION_LIGHTING_CO_LTD = 0x0696,
    [Description("Shenzhen LED Innovator Technology Co., Ltd")]
    Shenzhen_LED_Innovator_Technology_Co_Ltd = 0x0697,
    [Description("Techni-Lux")]
    Techni_Lux = 0x0698,
    [Description("SUB PRO. Light. Co., Ltd.")]
    SUB_PRO_Light_Co_Ltd = 0x069B,
    [Description("Light.Audio.Design")]
    Light_Audio_Design = 0x06A0,
    [Description("ProTec GmbH")]
    ProTec_GmbH = 0x06A1,
    [Description("RODLIGHT ALBRECHT SILBERBERGER")]
    RODLIGHT_ALBRECHT_SILBERBERGER = 0x06A3,
    [Description("GOLVER PROJECTS S.L.")]
    GOLVER_PROJECTS_SL = 0x06AC,
    [Description("LEDMAN OPTOELECTRONIC CO.,LTD.")]
    LEDMAN_OPTOELECTRONIC_CO_LTD = 0x06AD,
    [Description("CANARA LIGHTING INDUSTRIES PVT LTD")]
    CANARA_LIGHTING_INDUSTRIES_PVT_LTD = 0x06AE,
    [Description("ZHEJIANG JINGRI TECHNOLOGY CO.,LTD")]
    ZHEJIANG_JINGRI_TECHNOLOGY_CO_LTD = 0x06AF,
    [Description("NANOLUMENS, INC.")]
    NANOLUMENS_INC = 0x06B3,
    [Description("GUANGDONG VSHINE LIGHTING TECHNOLOGY CO.,LTD")]
    GUANGDONG_VSHINE_LIGHTING_TECHNOLOGY_CO_LTD = 0x06B6,
    [Description("GUANGZHOU DASEN LIGHTING CORPORATION LIMITED")]
    GUANGZHOU_DASEN_LIGHTING_CORPORATION_LIMITED = 0x06B9,
    [Description("Lightner")]
    Lightner = 0x06BA,
    [Description("IQ COMPANY Ltd.")]
    IQ_COMPANY_Ltd = 0x06BB,
    [Description("ANTILATENCY LTD")]
    ANTILATENCY_LTD = 0x06C0,
    [Description("COLORFUL LIGHT TECHNOLOGY CO., LTD.")]
    COLORFUL_LIGHT_TECHNOLOGY_CO_LTD = 0x06C1,
    [Description("RHENAC Systems GmbH")]
    RHENAC_Systems_GmbH = 0x06C4,
    [Description("ZHIYUN INFORMATION (INTERNATIONAL) TECHNOLOGY CO., LIMITED")]
    ZHIYUN_INFORMATION_INTERNATIONAL_TECHNOLOGY_CO_LIMITED = 0x06C5,
    [Description("L&L Luce&Light")]
    L_and_L_Luce_and_Light = 0x06C7,
    [Description("Dongguan Huiguan Culture Technology Co., Ltd.")]
    Dongguan_Huiguan_Culture_Technology_Co_Ltd = 0x06C8,
    [Description("PIXELERR TECHNOLOGIES PRIVATE LIMITED")]
    PIXELERR_TECHNOLOGIES_PRIVATE_LIMITED = 0x06C9,
    [Description("Leding")]
    Leding = 0x06CA,
    [Description("RGB Lights")]
    RGB_Lights = 0x06CC,
    [Description("CODEXA SOFTWARE (Pty) Ltd")]
    CODEXA_SOFTWARE_Pty_Ltd = 0x06CD,
    [Description("American-Pro International")]
    American_Pro_International = 0x06CE,
    [Description("AMIMOR sp. z o.o.")]
    AMIMOR_sp_z_oo = 0x06CF,
    [Description("BIRUN ELECTRONIC INDUSTRIAL CO., LTD")]
    BIRUN_ELECTRONIC_INDUSTRIAL_CO_LTD = 0x06D1,
    [Description("LIGHTSTAR (BEIJING) ELECTRONIC CORPORATION")]
    LIGHTSTAR_BEIJING_ELECTRONIC_CORPORATION = 0x06D2,
    [Description("Boerner Distribution International GmbH")]
    Boerner_Distribution_International_GmbH = 0x06D3,
    [Description("LED House Co., Ltd.")]
    LED_House_Co_Ltd = 0x06D4,
    [Description("Kinora SAS")]
    Kinora_SAS = 0x06D6,
    [Description("GUANGZHOU SUN-YUN TECHNOLOGY CO.,LTD")]
    GUANGZHOU_SUN_YUN_TECHNOLOGY_CO_LTD = 0x06D8,
    [Description("ELECTROCONCEPT SARL")]
    ELECTROCONCEPT_SARL = 0x06D9,
    [Description("SOMPI2.0 BV")]
    SOMPI2_0_BV = 0x06DC,
    [Description("GRUPPO SIGI SRLS")]
    GRUPPO_SIGI_SRLS = 0x06DD,
    [Description("SHENZHEN LONGRUN OPTOELECTRONIC CO., LTD")]
    SHENZHEN_LONGRUN_OPTOELECTRONIC_CO_LTD = 0x06E0,
    [Description("Burck IT GmbH & Co. KG")]
    Burck_IT_GmbH_and_Co_KG = 0x06E1,
    [Description("ScreenCo")]
    ScreenCo = 0x06E2,
    [Description("Dydell B.V.")]
    Dydell_BV = 0x06E4,
    [Description("Equipson S.A.")]
    Equipson_SA = 0x06E6,
    [Description("Vivalyte BV")]
    Vivalyte_BV = 0x06E8,
    [Description("SISTEMA Jsc")]
    SISTEMA_Jsc = 0x06EC,
    [Description("CTG sp. z o.o.")]
    CTG_sp_z_oo = 0x06F0,
    [Description("Aqualux Lighting")]
    Aqualux_Lighting = 0x06F1,
    [Description("BlackShield LDA")]
    BlackShield_LDA = 0x06F6,
    [Description("CHONGQING XINYUANHUI OPTOELECTRONIC TECHNOLOGY CO.,LTD")]
    CHONGQING_XINYUANHUI_OPTOELECTRONIC_TECHNOLOGY_CO_LTD = 0x06F8,
    [Description("OXYGEN SMD Ltd")]
    OXYGEN_SMD_Ltd = 0x0700,
    [Description("Drinelec")]
    Drinelec = 0x0702,
    [Description("Lightdiction")]
    Lightdiction = 0x0704,
    [Description("SHANGHAI FUJU LIGHTING TECHNOLOGY CO,.LTD")]
    SHANGHAI_FUJU_LIGHTING_TECHNOLOGY_CO_LTD = 0x0705,
    [Description("LINEAR TECHNOLOGIE")]
    LINEAR_TECHNOLOGIE = 0x0706,
    [Description("Conceptinetics Technologies and Consultancy Ltd.")]
    Conceptinetics_Technologies_and_Consultancy_Ltd = 0x0707,
    [Description("AK-LIGHT")]
    AK_LIGHT = 0x0708,
    [Description("NXT Lights")]
    NXT_Lights = 0x070A,
    [Description("F.&M. Vertrieb GmbH")]
    F_and_M_Vertrieb_GmbH = 0x070B,
    [Description("Pixout SIA")]
    Pixout_SIA = 0x070C,
    [Description("Lumenwerx ULC")]
    Lumenwerx_ULC = 0x070D,
    [Description("PragmaLab")]
    PragmaLab = 0x070E,
    [Description("Theatrelight New Zealand")]
    Theatrelight_New_Zealand = 0x070F,
    [Description("D.T.S. Illuminazione srl")]
    DTS_Illuminazione_srl = 0x0710,
    [Description("Halonix Technologies Pvt Ltd.")]
    Halonix_Technologies_Pvt_Ltd = 0x0711,
    [Description("Laser Imagineering GmbH")]
    Laser_Imagineering_GmbH = 0x0712,
    [Description("Artem Ltd.")]
    Artem_Ltd = 0x0716,
    [Description("Eagle Lite")]
    Eagle_Lite = 0x0718,
    [Description("YHX Visual")]
    YHX_Visual = 0x071A,
    [Description("TripleClear")]
    TripleClear = 0x071B,
    [Description("Moss LED Inc")]
    Moss_LED_Inc = 0x071F,
    [Description("Twoloox GmbH")]
    Twoloox_GmbH = 0x0720,
    [Description("PHC Lighting & BMS Sp. z o.o.")]
    PHC_Lighting_and_BMS_Sp_z_oo = 0x0724,
    [Description("S.C. Electro Max SRL")]
    SC_Electro_Max_SRL = 0x0729,
    [Description("NEWSUBSTANCE Ltd.")]
    NEWSUBSTANCE_Ltd = 0x072B,
    [Description("SGM A/S")]
    SGM_AS = 0x072C,
    [Description("Sting Alleman")]
    Sting_Alleman = 0x072D,
    [Description("RayComposer - R. Adams")]
    RayComposer_R_Adams = 0x072F,
    [Description("Galaxia Electronics")]
    Galaxia_Electronics = 0x0732,
    [Description("CPOINT")]
    CPOINT = 0x0734,
    [Description("AML Lighting Co.,LTD")]
    AML_Lighting_Co_LTD = 0x073A,
    [Description("Corsair Technology Ltd.")]
    Corsair_Technology_Ltd = 0x073B,
    [Description("Arkalumen")]
    Arkalumen = 0x0740,
    [Description("DMX Pro Sales, LLC")]
    DMX_Pro_Sales_LLC = 0x0744,
    [Description("Guangzhou Wingo Stage Light Co., Ltd")]
    Guangzhou_Wingo_Stage_Light_Co_Ltd = 0x0745,
    [Description("Candela LLC")]
    Candela_LLC = 0x0746,
    [Description("Chromateq")]
    Chromateq = 0x0748,
    [Description("Panasonic Electric Works Co., Ltd.")]
    Panasonic_Electric_Works_Co_Ltd = 0x074F,
    [Description("F&V Europe B.V.")]
    F_and_V_Europe_BV = 0x0753,
    [Description("Guangzhou Lightlion Lighting Control Technology Co., LTD")]
    Guangzhou_Lightlion_Lighting_Control_Technology_Co_LTD = 0x0754,
    [Description("IMPOLUX GmbH")]
    IMPOLUX_GmbH = 0x0758,
    [Description("CHRISTIAN GNAHORÉ")]
    CHRISTIAN_GNAHORE = 0x075D,
    [Description("TEKNiTS Middle East FZ LLC")]
    TEKNiTS_Middle_East_FZ_LLC = 0x075E,
    [Description("LEDEngin Inc.")]
    LEDEngin_Inc = 0x075F,
    [Description("Switch 2 Smart Tech")]
    Switch_2_Smart_Tech = 0x0762,
    [Description("Inteca GmbH")]
    Inteca_GmbH = 0x0764,
    [Description("MR-Space LLC")]
    MR_Space_LLC = 0x0766,
    [Description("BeamZ (Tronios B.V.)")]
    BeamZ_Tronios_BV = 0x076A,
    [Description("DecoLed, LLC")]
    DecoLed_LLC = 0x076E,
    [Description("M-Live s.r.l.")]
    M_Live_srl = 0x0770,
    [Description("SP-Quality")]
    SP_Quality = 0x0772,
    [Description("Papouch s.r.o.")]
    Papouch_sro = 0x0773,
    [Description("Guangzhou Hongcheng Stage Lighting Equipment Co., Ltd.")]
    Guangzhou_Hongcheng_Stage_Lighting_Equipment_Co_Ltd = 0x0774,
    [Description("lumenetix")]
    lumenetix = 0x0776,
    [Description("Antalya Elektronik Mühendislik Sanayi ve Tic Ltd Şti.")]
    Antalya_Elektronik_Muehendislik_Sanayi_ve_Tic_Ltd_Sti = 0x0777,
    [Description("Oblique Systems")]
    Oblique_Systems = 0x077A,
    [Description("GENLED Brands")]
    GENLED_Brands = 0x077B,
    [Description("Julien Raulot EI")]
    Julien_Raulot_EI = 0x077C,
    [Description("Zedfy GmbH")]
    Zedfy_GmbH = 0x0780,
    [Description("Profoto AB")]
    Profoto_AB = 0x0781,
    [Description("R9 Lighting")]
    R9_Lighting = 0x0782,
    [Description("PIXL Lighting Inc.")]
    PIXL_Lighting_Inc = 0x0784,
    [Description("DMXDesktop")]
    DMXDesktop = 0x0786,
    [Description("FATEC sarl")]
    FATEC_sarl = 0x078A,
    [Description("Anhui BeautyPower Electronics Technology Co.,Ltd")]
    Anhui_BeautyPower_Electronics_Technology_Co_Ltd = 0x078D,
    [Description("SHENZHEN BGLOPTO TECHNOLOGY Co., LTD.")]
    SHENZHEN_BGLOPTO_TECHNOLOGY_Co_LTD = 0x078E,
    [Description("MY-Semi Inc.")]
    MY_Semi_Inc = 0x0792,
    [Description("IMLTLED Technology Co., Ltd.")]
    IMLTLED_Technology_Co_Ltd = 0x0793,
    [Description("ARCPROLED Limited")]
    ARCPROLED_Limited = 0x0797,
    [Description("Pro Church Lights")]
    Pro_Church_Lights = 0x079B,
    [Description("Lexvision GmbH")]
    Lexvision_GmbH = 0x079E,
    [Description("VPS Group, LLC")]
    VPS_Group_LLC = 0x079F,
    [Description("Interface-Z")]
    Interface_Z = 0x07A1,
    [Description("Guangzhou GBR PROLIGHT GROUP CO.,LTD (GBR PROLIGHT)")]
    Guangzhou_GBR_PROLIGHT_GROUP_CO_LTD_GBR_PROLIGHT = 0x07A3,
    [Description("Shenzhen DEFG Co., Ltd")]
    Shenzhen_DEFG_Co_Ltd = 0x07A4,
    [Description("X LED Systems")]
    X_LED_Systems = 0x07A5,
    [Description("Tridonic GmbH & Co KG")]
    Tridonic_GmbH_and_Co_KG = 0x07A9,
    [Description("Elite Lighting Corp.")]
    Elite_Lighting_Corp = 0x07AB,
    [Description("ShowTex NV")]
    ShowTex_NV = 0x07AC,
    [Description("CLS LED BV")]
    CLS_LED_BV = 0x07AD,
    [Description("A-LITE B.V.")]
    A_LITE_BV = 0x07AE,
    [Description("ADDiCTiON BoX GbR")]
    ADDiCTiON_BoX_GbR = 0x07B0,
    [Description("TBF-PyroTec GmbH")]
    TBF_PyroTec_GmbH = 0x07B1,
    [Description("Shenzhen Fabulux Technology Co., Ltd")]
    Shenzhen_Fabulux_Technology_Co_Ltd = 0x07B3,
    [Description("Space Effects Ltda")]
    Space_Effects_Ltda = 0x07B4,
    [Description("ARM Automation, Inc")]
    ARM_Automation_Inc = 0x07B5,
    [Description("Minleon USA")]
    Minleon_USA = 0x07B6,
    [Description("Zhuhai Demi Technology Co., Ltd.")]
    Zhuhai_Demi_Technology_Co_Ltd = 0x07B8,
    [Description("Tradia Co., LTD")]
    Tradia_Co_LTD = 0x07BA,
    [Description("Shenzhen SOSEN Electronics Co., Ltd.")]
    Shenzhen_SOSEN_Electronics_Co_Ltd = 0x07BB,
    [Description("Sanko Device Co.Ltd.")]
    Sanko_Device_Co_Ltd = 0x07BE,
    [Description("d&b Solutions Ltd")]
    d_and_b_Solutions_Ltd = 0x07BF,
    [Description("Code Mercenaries GmbH")]
    Code_Mercenaries_GmbH = 0x07C0,
    [Description("BOOQlight BV")]
    BOOQlight_BV = 0x07C2,
    [Description("SBS Lighting LLC")]
    SBS_Lighting_LLC = 0x07C5,
    [Description("BK Lighting")]
    BK_Lighting = 0x07C6,
    [Description("Logistic Lights GmbH")]
    Logistic_Lights_GmbH = 0x07C7,
    [Description("Sidus Link Ltd.")]
    Sidus_Link_Ltd = 0x07C8,
    [Description("ilLumenate Lighting")]
    ilLumenate_Lighting = 0x07CB,
    [Description("Griven S.r.l.")]
    Griven_Srl = 0x07CC,
    [Description("Fresh AV Labs")]
    Fresh_AV_Labs = 0x07CD,
    [Description("MH-Sound")]
    MH_Sound = 0x07CF,
    [Description("Made By Mouse LTD")]
    Made_By_Mouse_LTD = 0x07D1,
    [Description("Guangdong The One Studio Co., Limited")]
    Guangdong_The_One_Studio_Co_Limited = 0x07D2,
    [Description("Sense Solutions")]
    Sense_Solutions = 0x07D4,
    [Description("PHIDA Stage Equipment Co., Ltd")]
    PHIDA_Stage_Equipment_Co_Ltd = 0x07D5,
    [Description("Lite Puter Enterprise Co., Ltd.")]
    Lite_Puter_Enterprise_Co_Ltd = 0x07D6,
    [Description("StageKraft")]
    StageKraft = 0x07D8,
    [Description("Flytech s.r.l.")]
    Flytech_srl = 0x07DA,
    [Description("Foshan Yihe Technology Co., Ltd")]
    Foshan_Yihe_Technology_Co_Ltd = 0x07DB,
    [Description("EVLight (Guangzhou) Co.,Ltd.")]
    EVLight_Guangzhou_Co_Ltd = 0x07DC,
    [Description("Olivers Technology Inc.")]
    Olivers_Technology_Inc = 0x07E0,
    [Description("Lumi-Tru LTD")]
    Lumi_Tru_LTD = 0x07E2,
    [Description("Lichtlogistik LED Support GmbH")]
    Lichtlogistik_LED_Support_GmbH = 0x07E3,
    [Description("Media Graph")]
    Media_Graph = 0x07E4,
    [Description("TMI Electronics")]
    TMI_Electronics = 0x07E5,
    [Description("ROCKETSIGN Technology HK Ltd")]
    ROCKETSIGN_Technology_HK_Ltd = 0x07E8,
    [Description("TechLink Co., Ltd.")]
    TechLink_Co_Ltd = 0x07E9,
    [Description("Le Maitre Ltd")]
    Le_Maitre_Ltd = 0x07EA,
    [Description("Image Show LLC")]
    Image_Show_LLC = 0x07EC,
    [Description("Lightjams Inc.")]
    Lightjams_Inc = 0x07ED,
    [Description("Guangzhou V-Show Pro Lighting Co., Ltd.")]
    Guangzhou_V_Show_Pro_Lighting_Co_Ltd = 0x07EF,
    [Description("Lifud Technology Co., Ltd")]
    Lifud_Technology_Co_Ltd = 0x07F0,
    [Description("CB Electronics")]
    CB_Electronics = 0x07F2,
    [Description("Sam Light")]
    Sam_Light = 0x07F3,
    [Description("LED Flex Ltd.")]
    LED_Flex_Ltd = 0x07F4,
    [Description("Shenzhen ATENTI Technologies Co., Ltd")]
    Shenzhen_ATENTI_Technologies_Co_Ltd = 0x07F5,
    [Description("Electric Distribution Systems")]
    Electric_Distribution_Systems = 0x07F6,
    [Description("Dakco Technologies Co., Ltd.")]
    Dakco_Technologies_Co_Ltd = 0x07F7,
    [Description("Ultimate Technology Solutions GmbH")]
    Ultimate_Technology_Solutions_GmbH = 0x07F8,
    [Description("Bion Technologies GmbH")]
    Bion_Technologies_GmbH = 0x07F9,
    [Description("Shenzhen Pony Systems Tech Co., Ltd.")]
    Shenzhen_Pony_Systems_Tech_Co_Ltd = 0x07FA,
    [Description("Electro Mind Co., Ltd.")]
    Electro_Mind_Co_Ltd = 0x07FC,
    [Description("THELIGHT Luminary for Cine and TV S.L.")]
    THELIGHT_Luminary_for_Cine_and_TV_SL = 0x07FD,
    [Description("Shenzhen Apexls Optoelectronic Co., Ltd.")]
    Shenzhen_Apexls_Optoelectronic_Co_Ltd = 0x07FE,
    [Description("Guangzhou HOMEI LIGHT Manufacturer")]
    Guangzhou_HOMEI_LIGHT_Manufacturer = 0x07FF,
    [Description("Hongyeah Light")]
    Hongyeah_Light = 0x0800,
    [Description("Foshan Favolite Stage Lighting Co., Ltd.")]
    Foshan_Favolite_Stage_Lighting_Co_Ltd = 0x0801,
    [Description("AstralPool")]
    AstralPool = 0x0802,
    [Description("Guangzhou FutureColor Electronic Technology Co., Ltd.")]
    Guangzhou_FutureColor_Electronic_Technology_Co_Ltd = 0x0803,
    [Description("K&G Visual Technology")]
    K_and_G_Visual_Technology = 0x0804,
    [Description("T.C.M. Light-Solutions")]
    TCM_Light_Solutions = 0x0805,
    [Description("Air Giants Limited")]
    Air_Giants_Limited = 0x0806,
    [Description("Event Lighting Pty, Ltd.")]
    Event_Lighting_Pty_Ltd = 0x0807,
    [Description("Cooper Lighting - Zero 88")]
    Cooper_Lighting_Zero_88 = 0x0808,
    [Description("mumoco GmbH")]
    mumoco_GmbH = 0x0809,
    [Description("Shenzhen FantaLED Electronics Co., Ltd")]
    Shenzhen_FantaLED_Electronics_Co_Ltd = 0x080A,
    [Description("BANDINAMU CO., LTD.")]
    BANDINAMU_CO_LTD = 0x080B,
    [Description("OPTO Projects Pty Ltd")]
    OPTO_Projects_Pty_Ltd = 0x080C,
    [Description("HBJ Elektronik")]
    HBJ_Elektronik = 0x080D,
    [Description("NavoLabs")]
    NavoLabs = 0x080F,
    [Description("BDS Studios")]
    BDS_Studios = 0x0810,
    [Description("V-PRO")]
    V_PRO = 0x0811,
    [Description("Yamagiwa Corporation")]
    Yamagiwa_Corporation = 0x0812,
    [Description("Shenzhen Scenico Optoelectronic Co., Ltd.")]
    Shenzhen_Scenico_Optoelectronic_Co_Ltd = 0x0813,
    [Description("squareV")]
    squareV = 0x0814,
    [Description("Q Squared Systems, LLC")]
    Q_Squared_Systems_LLC = 0x0815,
    [Description("Benjamin Graf Ton- und Medientechnik")]
    Benjamin_Graf_Ton_und_Medientechnik = 0x0816,
    [Description("Guangzhou Rainstar Photoelectric Technology Co.,Ltd")]
    Guangzhou_Rainstar_Photoelectric_Technology_Co_Ltd = 0x081B,
    [Description("MR Electronics Ltd.")]
    MR_Electronics_Ltd = 0x081C,
    [Description("LOBO Electronic GmbH")]
    LOBO_Electronic_GmbH = 0x081E,
    [Description("Hangzhou YD Illumination Co., Ltd")]
    Hangzhou_YD_Illumination_Co_Ltd = 0x0822,
    [Description("Opito Labs GmbH")]
    Opito_Labs_GmbH = 0x0823,
    [Description("Almotechnos CO.,LTD.")]
    Almotechnos_CO_LTD = 0x0824,
    [Description("Easy Wireless Hire Limited t/a CORE Lighting")]
    Easy_Wireless_Hire_Limited_t_a_CORE_Lighting = 0x0826,
    [Description("PIXREAL")]
    PIXREAL = 0x0827,
    [Description("CR-TEC Photoelectric")]
    CR_TEC_Photoelectric = 0x0829,
    [Description("Theatrically Jerry LLC")]
    Theatrically_Jerry_LLC = 0x082A,
    [Description("Changsha ZMIOT Co., Ltd.")]
    Changsha_ZMIOT_Co_Ltd = 0x082B,
    [Description("RIVA GmbH Engineering")]
    RIVA_GmbH_Engineering = 0x082C,
    [Description("QubiCast GmbH")]
    QubiCast_GmbH = 0x082E,
    [Description("PulseWorx")]
    PulseWorx = 0x0830,
    [Description("Jim Eischen Designs LLC")]
    Jim_Eischen_Designs_LLC = 0x0831,
    [Description("Shenzhen EXC-LED Technology Co.,Ltd")]
    Shenzhen_EXC_LED_Technology_Co_Ltd = 0x0832,
    [Description("Guangdong Fahold Electronics Co., Ltd.")]
    Guangdong_Fahold_Electronics_Co_Ltd = 0x0835,
    [Description("Nyvoll Lys")]
    Nyvoll_Lys = 0x0836,
    [Description("W Technology")]
    W_Technology = 0x0837,
    [Description("LaserAV")]
    LaserAV = 0x0838,
    [Description("Bright Ideas Custom Electronics Inc.")]
    Bright_Ideas_Custom_Electronics_Inc = 0x083A,
    [Description("TDT Productions")]
    TDT_Productions = 0x083C,
    [Description("Siluj Iluminacion S.L.U.")]
    Siluj_Iluminacion_SLU = 0x083D,
    [Description("Guangdong Hua Chen Film & Television Stage Project Co., Ltd.")]
    Guangdong_Hua_Chen_Film_and_Television_Stage_Project_Co_Ltd = 0x083E,
    [Description("Shenzhen LeiFei Lighting Technologies Co.,Ltd.")]
    Shenzhen_LeiFei_Lighting_Technologies_Co_Ltd = 0x083F,
    [Description("Shenzhen Zwich Science and Technology Co.Ltd.")]
    Shenzhen_Zwich_Science_and_Technology_Co_Ltd = 0x0840,
    [Description("Guangzhou ICON Lighting Co.,Ltd")]
    Guangzhou_ICON_Lighting_Co_Ltd = 0x0841,
    [Description("Hunix Co., Ltd.")]
    Hunix_Co_Ltd = 0x0842,
    [Description("BHL Lichttechniek")]
    BHL_Lichttechniek = 0x0843,
    [Description("Cush Light LLC")]
    Cush_Light_LLC = 0x0845,
    [Description("LDR - Luci della Ribalta Srl")]
    LDR_Luci_della_Ribalta_Srl = 0x0846,
    [Description("SlightLight AB")]
    SlightLight_AB = 0x0847,
    [Description("SLC - Static Light Company Ltd")]
    SLC_Static_Light_Company_Ltd = 0x0848,
    [Description("Neon Circus Ltd")]
    Neon_Circus_Ltd = 0x084B,
    [Description("Guangzhou Ba Lin Electronic Technology Co., Ltd.")]
    Guangzhou_Ba_Lin_Electronic_Technology_Co_Ltd = 0x084C,
    [Description("Guangzhou NECO Stage Lighting Factory")]
    Guangzhou_NECO_Stage_Lighting_Factory = 0x084D,
    [Description("RGBshine Technology Co. Ltd.")]
    RGBshine_Technology_Co_Ltd = 0x084E,
    [Description("Mantic Lighting Co.,Ltd")]
    Mantic_Lighting_Co_Ltd = 0x084F,
    [Description("Proland Group, LLC")]
    Proland_Group_LLC = 0x0850,
    [Description("Junction Inc. Ltd")]
    Junction_Inc_Ltd = 0x0851,
    [Description("SHD Systems Ltd")]
    SHD_Systems_Ltd = 0x0852,
    [Description("Royal Ballet and Opera")]
    Royal_Ballet_and_Opera = 0x0853,
    [Description("NEC Display Solutions, Ltd. / Sharp NEC Display Solutions, Ltd. / Sharp Corporation")]
    NEC_Display_Solutions_Ltd = 0x0854,
    [Description("GODOX Photo Equipment Co., Ltd.")]
    GODOX_Photo_Equipment_Co_Ltd = 0x0855,
    [Description("Ctrl Element ehf")]
    Ctrl_Element_ehf = 0x0856,
    [Description("BOS Lighting")]
    BOS_Lighting = 0x0857,
    [Description("Juno Lighting Group")]
    Juno_Lighting_Group = 0x0858,
    [Description("Guangzhou Ming Jing Stage Light Equipment Co., Ltd.")]
    Guangzhou_Ming_Jing_Stage_Light_Equipment_Co_Ltd = 0x085A,
    [Description("Tolifo (Dongguan) Photographic Equipment Co. Ltd")]
    Tolifo_Dongguan_Photographic_Equipment_Co_Ltd = 0x085B,
    [Description("MMS Distribution Ltd")]
    MMS_Distribution_Ltd = 0x085E,
    [Description("Media Visions, Inc.")]
    Media_Visions_Inc = 0x085F,
    [Description("Resolution X Pty Ltd")]
    Resolution_X_Pty_Ltd = 0x0860,
    [Description("OneEightyOne B.V.")]
    OneEightyOne_BV = 0x0861,
    [Description("illuminous")]
    illuminous = 0x0862,
    [Description("XTEC Industries Pte Ltd")]
    XTEC_Industries_Pte_Ltd = 0x0863,
    [Description("Hangzhou Youte Power., Co. Ltd")]
    Hangzhou_Youte_Power_Co_Ltd = 0x0864,
    [Description("Contrade GmbH")]
    Contrade_GmbH = 0x0865,
    [Description("PAL Lighting")]
    PAL_Lighting = 0x0866,
    [Description("Huizhou LATU Film Equipment Co., Ltd")]
    Huizhou_LATU_Film_Equipment_Co_Ltd = 0x0867,
    [Description("Ushio America, Inc.")]
    Ushio_America_Inc = 0x0868,
    [Description("Club Cannon LLC")]
    Club_Cannon_LLC = 0x0869,
    [Description("Shenzhen Chip Optech Co.,LTD")]
    Shenzhen_Chip_Optech_Co_LTD = 0x086A,
    [Description("Anzhee Group")]
    Anzhee_Group = 0x086B,
    [Description("Bafa Elektronik ve Işık Tasarımları Sanayii Ticaret LTD Sti.")]
    Bafa_Elektronik_ve_Isik_Tasarimlari_Sanayii_Ticaret_LTD_Sti = 0x086C,
    [Description("Velaflame, LLC")]
    Velaflame_LLC = 0x086D,
    [Description("Guangzhou Hi-LTTE Electronics Technology Co.,Ltd")]
    Guangzhou_Hi_LTTE_Electronics_Technology_Co_Ltd = 0x086E,
    [Description("MARTINI RUS LLC")]
    MARTINI_RUS_LLC = 0x086F,
    [Description("Hunan YESTECH Optoelectronic Co., Ltd")]
    Hunan_YESTECH_Optoelectronic_Co_Ltd = 0x0870,
    [Description("Changsha Maya Special Effects Equipment Co., Ltd")]
    Changsha_Maya_Special_Effects_Equipment_Co_Ltd = 0x0871,
    [Description("GigaTera Lighting Inc.")]
    GigaTera_Lighting_Inc = 0x0872,
    [Description("Guangzhou BKLite Stage Lighting Equipment Co.,LTD")]
    Guangzhou_BKLite_Stage_Lighting_Equipment_Co_LTD = 0x0873,
    [Description("Snow Professional Lighting")]
    Snow_Professional_Lighting = 0x0874,
    [Description("ARC Solid-State Lighting Corp.")]
    ARC_Solid_State_Lighting_Corp = 0x0875,
    [Description("Power Gems LTD")]
    Power_Gems_LTD = 0x0876,
    [Description("Skaff New Zealand Ltd")]
    Skaff_New_Zealand_Ltd = 0x0877,
    [Description("OTTEC Technology GmbH")]
    OTTEC_Technology_GmbH = 0x0878,
    [Description("Dextra Group Plc")]
    Dextra_Group_Plc = 0x087A,
    [Description("About Time Technologies")]
    About_Time_Technologies = 0x087B,
    [Description("Telectran International Pty Ltd.")]
    Telectran_International_Pty_Ltd = 0x087C,
    [Description("TPV Technology Group")]
    TPV_Technology_Group = 0x087D,
    [Description("Premier Sports Lighting, LLC")]
    Premier_Sports_Lighting_LLC = 0x087F,
    [Description("GuangZhou LiDang Technology Inc.")]
    GuangZhou_LiDang_Technology_Inc = 0x0880,
    [Description("Shenzhen Genesis-Systech Co., Ltd.")]
    Shenzhen_Genesis_Systech_Co_Ltd = 0x0881,
    [Description("Beamtec Limited Co.")]
    Beamtec_Limited_Co = 0x0882,
    [Description("CEE Lighting Equipment Co.Ltd")]
    CEE_Lighting_Equipment_Co_Ltd = 0x0883,
    [Description("Bright Group")]
    Bright_Group = 0x0884,
    [Description("SIRS-E")]
    SIRS_E = 0x0885,
    [Description("KLIK Systems")]
    KLIK_Systems = 0x0886,
    [Description("PrimOtek s.r.l.s.")]
    PrimOtek_srls = 0x0887,
    [Description("Banglux Lighting Technology Co., Ltd.")]
    Banglux_Lighting_Technology_Co_Ltd = 0x0888,
    [Description("Guangzhou Shenghui Electronic Technology Co., Ltd")]
    Guangzhou_Shenghui_Electronic_Technology_Co_Ltd = 0x0889,
    [Description("Highendled Electronics Company Limited")]
    Highendled_Electronics_Company_Limited = 0x088A,
    [Description("Shenzhen Doit Vision Co., Ltd")]
    Shenzhen_Doit_Vision_Co_Ltd = 0x088B,
    [Description("Guangzhou Yi Sheng Yuan Electronic Co.,Ltd(Esun)")]
    Guangzhou_Yi_Sheng_Yuan_Electronic_Co_Ltd_Esun = 0x088C,
    [Description("Guangzhou Ling Yang lighting Science and Technology Co.,Ltd")]
    Guangzhou_Ling_Yang_lighting_Science_and_Technology_Co_Ltd = 0x088D,
    [Description("Stage One International Co., Ltd.")]
    Stage_One_International_Co_Ltd = 0x088E,
    [Description("First Design System Inc.")]
    First_Design_System_Inc = 0x088F,
    [Description("Taurus Light Co.,Limited")]
    Taurus_Light_Co_Limited = 0x0890,
    [Description("Feiner Lichttechnik GMBH")]
    Feiner_Lichttechnik_GMBH = 0x0891,
    [Description("DongGuan Ruishen Technology Co.,Ltd")]
    DongGuan_Ruishen_Technology_Co_Ltd = 0x0892,
    [Description("Brighten LED Lighting Limited")]
    Brighten_LED_Lighting_Limited = 0x0893,
    [Description("Dongguan HCP Technology Co., Ltd.")]
    Dongguan_HCP_Technology_Co_Ltd = 0x0894,
    [Description("Dolby Laboratories, Inc.")]
    Dolby_Laboratories_Inc = 0x0895,
    [Description("CSD Design and Fabrication")]
    CSD_Design_and_Fabrication = 0x0896,
    [Description("Guangzhou Mingrui Lighting Equipment Co., Ltd.")]
    Guangzhou_Mingrui_Lighting_Equipment_Co_Ltd = 0x0897,
    [Description("AEC ILLUMINAZIONE SRL")]
    AEC_ILLUMINAZIONE_SRL = 0x0898,
    [Description("Shenzhen Huimont Technology Co., Ltd")]
    Shenzhen_Huimont_Technology_Co_Ltd = 0x0899,
    [Description("ADL Electronics Ltd.")]
    ADL_Electronics_Ltd = 0x089A,
    [Description("Guangzhou Shenhe Stage Lighting Equipment Co., Ltd.")]
    Guangzhou_Shenhe_Stage_Lighting_Equipment_Co_Ltd = 0x089B,
    [Description("SWIT Electronics Co.,Ltd")]
    SWIT_Electronics_Co_Ltd = 0x089C,
    [Description("gobo.ws")]
    gobo_ws = 0x089D,
    [Description("Cronic Lighting")]
    Cronic_Lighting = 0x089E,
    [Description("Glasson Electronics Ltd")]
    Glasson_Electronics_Ltd = 0x089F,
    [Description("Liminal Space, Inc.")]
    Liminal_Space_Inc = 0x08A0,
    [Description("Shenzhen Gloshine Technology Co., Ltd")]
    Shenzhen_Gloshine_Technology_Co_Ltd = 0x08A1,
    [Description("Guangzhou Gesida Light Equipment Co., Ltd.")]
    Guangzhou_Gesida_Light_Equipment_Co_Ltd = 0x08A2,
    [Description("Redot Visual Effect Technologies (Shenzhen) Co., Ltd")]
    Redot_Visual_Effect_Technologies_Shenzhen_Co_Ltd = 0x08A3,
    [Description("Adam Hall GmbH")]
    Adam_Hall = 0x08A4,
    [Description("White Wing Logic")]
    White_Wing_Logic = 0x08A5,
    [Description("impulswerk.de")]
    impulswerk_de = 0x08A6,
    [Description("GuangZhou Deliya Opto-electronic Tech Co., Ltd")]
    GuangZhou_Deliya_Opto_electronic_Tech_Co_Ltd = 0x08A7,
    [Description("Guangzhou Yunpeng Lighting Equipment Co. Ltd.")]
    Guangzhou_Yunpeng_Lighting_Equipment_Co_Ltd = 0x08A8,
    [Description("Lighten Corp.")]
    Lighten_Corp = 0x08A9,
    [Description("PiXL Factory")]
    PiXL_Factory = 0x08AA,
    [Description("Qdot Lighting Limited")]
    Qdot_Lighting_Limited = 0x08AB,
    [Description("Bushveld Labs")]
    Bushveld_Labs = 0x08AC,
    [Description("Optical Productions LLC")]
    Optical_Productions_LLC = 0x08AD,
    [Description("Technical Audio Group Pty Ltd")]
    Technical_Audio_Group_Pty_Ltd = 0x08AE,
    [Description("AAdyn Technology")]
    AAdyn_Technology = 0x08AF,
    [Description("KIM Lighting")]
    KIM_Lighting = 0x08B0,
    [Description("Fujian Starnet Evideo Information System Co.,Ltd.")]
    Fujian_Starnet_Evideo_Information_System_Co_Ltd = 0x08B1,
    [Description("MCI Group")]
    MCI_Group = 0x08B2,
    [Description("Stealth Light srl")]
    Stealth_Light_srl = 0x08B3,
    [Description("Ledera Technology Co.,Ltd")]
    Ledera_Technology_Co_Ltd = 0x08B4,
    [Description("ShenZhen Sunny Xiao Technology Co., Ltd.")]
    ShenZhen_Sunny_Xiao_Technology_Co_Ltd = 0x08B5,
    [Description("Graf Lichttechnik UG")]
    Graf_Lichttechnik_UG = 0x08B6,
    [Description("Moon-O-Vations LLC")]
    Moon_O_Vations_LLC = 0x08B7,
    [Description("LEDScape Lighting")]
    LEDScape_Lighting = 0x08B8,
    [Description("Guangzhou Hua Rong Electronic Technology Co., Ltd.")]
    Guangzhou_Hua_Rong_Electronic_Technology_Co_Ltd = 0x08B9,
    [Description("Meteor Lighting")]
    Meteor_Lighting = 0x08BA,
    [Description("Guangzhou CHEN Electronic Technology Co., Ltd.")]
    Guangzhou_CHEN_Electronic_Technology_Co_Ltd = 0x08BB,
    [Description("Michael Parkin")]
    Michael_Parkin = 0x08BC,
    [Description("Lug Light Factory Sp. z o. o.")]
    Lug_Light_Factory_Sp_z_o_o = 0x08BD,
    [Description("Shenzhen FloatStone Technology Co., Ltd.")]
    Shenzhen_FloatStone_Technology_Co_Ltd = 0x08BE,
    [Description("Times Square Stage Lighting Inc.")]
    Times_Square_Stage_Lighting_Inc = 0x08BF,
    [Description("Real Tech International LTD.")]
    Real_Tech_International_LTD = 0x08C0,
    [Description("Project SSSHH Incorporated")]
    Project_SSSHH_Incorporated = 0x08C1,
    [Description("Guangzhou Huipu Stage Effect Equipment Co., Ltd")]
    Guangzhou_Huipu_Stage_Effect_Equipment_Co_Ltd = 0x08C2,
    [Description("Guangzhou Spark Stage Equipment Co. Ltd")]
    Guangzhou_Spark_Stage_Equipment_Co_Ltd = 0x08C3,
    [Description("Jacek Wagner")]
    Jacek_Wagner = 0x08C4,
    [Description("EHRGEIZ Lichttechnik GmbH")]
    EHRGEIZ_Lichttechnik_GmbH = 0x08C5,
    [Description("Guangzhou Ever Famous Electronic Co.,Ltd")]
    Guangzhou_Ever_Famous_Electronic_Co_Ltd = 0x08C6,
    [Description("Shenzhen SOSTRON Technology Co., Ltd")]
    Shenzhen_SOSTRON_Technology_Co_Ltd = 0x08C7,
    [Description("Guangzhou Moli Stage Equipment Co.,Ltd")]
    Guangzhou_Moli_Stage_Equipment_Co_Ltd = 0x08C8,
    [Description("LEDitgo Videowall Germany GmbH")]
    LEDitgo_Videowall_Germany_GmbH = 0x08C9,
    [Description("Foshan City Xuandao Optoelectronics Equipment Co., Ltd")]
    Foshan_City_Xuandao_Optoelectronics_Equipment_Co_Ltd = 0x08CA,
    [Description("Practical LEDs.com")]
    Practical_LEDs_com = 0x08CB,
    [Description("Guangzhou Santu Stage Lighting Equipment Co.Ltd")]
    Guangzhou_Santu_Stage_Lighting_Equipment_Co_Ltd = 0x08CC,
    [Description("RAVE.productions")]
    RAVE_productions = 0x08CD,
    [Description("Zhejiang DGX Electronic Technology Co.,Ltd")]
    Zhejiang_DGX_Electronic_Technology_Co_Ltd = 0x08CE,
    [Description("Nanjing Lopu Co., Ltd")]
    Nanjing_Lopu_Co_Ltd = 0x08CF,
    [Description("Image Engineering")]
    Image_Engineering = 0x08D0,
    [Description("Shenzhen Leqi Network Technology Co., Ltd.")]
    Shenzhen_Leqi_Network_Technology_Co_Ltd = 0x08D1,
    [Description("Curious Devices Ltd.")]
    Curious_Devices_Ltd = 0x08D2,
    [Description("SVI Public Company Limited")]
    SVI_Public_Company_Limited = 0x08D3,
    [Description("Sensa-Lite Ltd.")]
    Sensa_Lite_Ltd = 0x08D4,
    [Description("Sense Effects")]
    Sense_Effects = 0x08D5,
    [Description("Guangzhou Precision Vision Intelligent Equipment Co, Ltd")]
    Guangzhou_Precision_Vision_Intelligent_Equipment_Co_Ltd = 0x08D6,
    [Description("PatternAgents, LLC")]
    PatternAgents_LLC = 0x08D7,
    [Description("W.A. Benjamin Electric Co.")]
    WA_Benjamin_Electric_Co = 0x08D8,
    [Description("STILED")]
    STILED = 0x08D9,
    [Description("PLC Intelligent Technology (Shanghai) Co., Ltd.")]
    PLC_Intelligent_Technology_Shanghai_Co_Ltd = 0x08DA,
    [Description("Shenzhen iDisplay Technology Co.,Ltd")]
    Shenzhen_iDisplay_Technology_Co_Ltd = 0x08DB,
    [Description("Splenditech Asia Pacific Limited")]
    Splenditech_Asia_Pacific_Limited = 0x08DC,
    [Description("Matthew Tong")]
    Matthew_Tong = 0x08DD,
    [Description("Delta Electronics (Jiangsu) Ltd.")]
    Delta_Electronics_Jiangsu_Ltd = 0x08DE,
    [Description("DetaiLED Solutions")]
    DetaiLED_Solutions = 0x08DF,
    [Description("Red Arrow Controls")]
    Red_Arrow_Controls = 0x08E0,
    [Description("Shenzhen CLT Electronics Co.,LTD")]
    Shenzhen_CLT_Electronics_Co_LTD = 0x08E1,
    [Description("Particle Studio Ltd.")]
    Particle_Studio_Ltd = 0x08E2,
    [Description("Guangzhou JinZhiHui Electronic Technology Co.,Ltd.")]
    Guangzhou_JinZhiHui_Electronic_Technology_Co_Ltd = 0x08E3,
    [Description("LMP Lichttechnik Vertriebsgesellschaft GmbH & Co KG")]
    LMP_Lichttechnik_Vertriebsgesellschaft = 0x08E4,
    [Description("Digital Review")]
    Digital_Review = 0x08E5,
    [Description("Shenzhen VisionMax Technology Co., Ltd")]
    Shenzhen_VisionMax_Technology_Co_Ltd = 0x08E6,
    [Description("3A Guangzhou Electronics Co., Ltd")]
    _3A_Guangzhou_Electronics_Co_Ltd = 0x08E7,
    [Description("North Engineering")]
    North_Engineering = 0x08E8,
    [Description("Changchun Cedar Electronic Technology Co.,Ltd.")]
    Changchun_Cedar_Electronic_Technology_Co_Ltd = 0x08EA,
    [Description("Guangzhou Lixin Lighting Co., Ltd.")]
    Guangzhou_Lixin_Lighting_Co_Ltd = 0x08EB,
    [Description("Marvin Nadrowski")]
    Marvin_Nadrowski = 0x08EC,
    [Description("ShowLED")]
    ShowLED = 0x08ED,
    [Description("Spacelights")]
    Spacelights = 0x08EE,
    [Description("Guangzhou RuiYang lighting technology co. LTD.")]
    Guangzhou_RuiYang_lighting_technology_co_LTD = 0x08EF,
    [Description("Guang Dong LMJ Lighting Co., Ltd")]
    Guang_Dong_LMJ_Lighting_Co_Ltd = 0x08F0,
    [Description("SanDevices, LLC")]
    SanDevices_LLC = 0x08F1,
    [Description("Virtualny Agronom Ltd.")]
    Virtualny_Agronom_Ltd = 0x08F2,
    [Description("Outdoor Lasers Ltd.")]
    Outdoor_Lasers_Ltd = 0x08F3,
    [Description("MC Electronic Technology(GZ) Co., Ltd.")]
    MC_Electronic_Technology_GZ_Co_Ltd = 0x08F4,
    [Description("Fufeng lighting")]
    Fufeng_lighting = 0x08F5,
    [Description("Eulum Design, LLC")]
    Eulum_Design_LLC = 0x08F6,
    [Description("Neotek Lighting")]
    Neotek_Lighting = 0x08F7,
    [Description("Liberal Logic Inc.")]
    Liberal_Logic_Inc = 0x08F8,
    [Description("ACS - Ackerman Computer Sciences")]
    ACS_Ackerman_Computer_Sciences = 0x08F9,
    [Description("Phaton Lighting Co., Ltd.")]
    Phaton_Lighting_Co_Ltd = 0x08FA,
    [Description("RPA Electronic Solutions Inc.")]
    RPA_Electronic_Solutions_Inc = 0x08FB,
    [Description("Lights By Brian")]
    Lights_By_Brian = 0x08FC,
    [Description("Koto Electric Co., Ltd.")]
    Koto_Electric_Co_Ltd = 0x08FD,
    [Description("Zhuhai Shengchang Electronics Co., Ltd.")]
    Zhuhai_Shengchang_Electronics_Co_Ltd = 0x08FE,
    [Description("nomos system AG")]
    nomos_system_AG = 0x08FF,
    [Description("nox multimedia GmbH")]
    nox_multimedia_GmbH = 0x0900,
    [Description("GermTec GmbH & Co. KG")]
    GermTec_GmbH_and_Co_KG = 0x0901,
    [Description("DongGuan Betterway Lighting Co.,Ltd")]
    DongGuan_Betterway_Lighting_Co_Ltd = 0x0902,
    [Description("Shenzhen INFiLED Electronics, Ltd.")]
    Shenzhen_INFiLED_Electronics_Ltd = 0x0903,
    [Description("Bigbear Co., Ltd.")]
    Bigbear_Co_Ltd = 0x0904,
    [Description("Locimation Pty Ltd")]
    Locimation_Pty_Ltd = 0x0905,
    [Description("Crystal Technica Limited")]
    Crystal_Technica_Limited = 0x0906,
    [Description("Shenzhen GCL Electronics Co., Ltd")]
    Shenzhen_GCL_Electronics_Co_Ltd = 0x0907,
    [Description("Guangzhou DeLong Stage Equipment Co., Ltd.")]
    Guangzhou_DeLong_Stage_Equipment_Co_Ltd = 0x0908,
    [Description("Beijing Starlight Electronics Co., Ltd.")]
    Beijing_Starlight_Electronics_Co_Ltd = 0x0909,
    [Description("Jiangmen Seekway Technology Limited")]
    Jiangmen_Seekway_Technology_Limited = 0x090A,
    [Description("StarLighting")]
    StarLighting = 0x090B,
    [Description("GRE Alpha")]
    GRE_Alpha = 0x090C,
    [Description("Sichuan esRadio Technology Co., Ltd")]
    Sichuan_esRadio_Technology_Co_Ltd = 0x090E,
    [Description("Shenzhen Dingli Display Technology Co., Ltd")]
    Shenzhen_Dingli_Display_Technology_Co_Ltd = 0x090F,
    [Description("Shenzhen Tecnon EXCO-Vision Technology Co., Ltd.")]
    Shenzhen_Tecnon_EXCO_Vision_Technology_Co_Ltd = 0x0910,
    [Description("Guangzhou Aceda Professional Lighting Co., Ltd.")]
    Guangzhou_Aceda_Professional_Lighting_Co_Ltd = 0x0911,
    [Description("ags - Wissenschaftliche Arbeitsgemeinschaft fur Studio- und Senderfragen")]
    ags_Wissenschaftliche_Arbeitsgemeinschaft_fur_Studio_und_Senderfragen = 0x0912,
    [Description("Guangzhou ECK Light Equipment Company Limited")]
    Guangzhou_ECK_Light_Equipment_Company_Limited = 0x0913,
    [Description("Xenio")]
    Xenio = 0x0914,
    [Description("Guangzhou Chuangfeng Photoelectric Equipment Co., Ltd.")]
    Guangzhou_Chuangfeng_Photoelectric_Equipment_Co_Ltd = 0x0915,
    [Description("ACTOR-MATE CO., LTD.")]
    ACTOR_MATE_CO_LTD = 0x0916,
    [Description("Gavtronics")]
    Gavtronics = 0x0917,
    [Description("David O Smith Design")]
    David_O_Smith_Design = 0x0918,
    [Description("Foshan Leiyuan Photoelectric Co., LTD")]
    Foshan_Leiyuan_Photoelectric_Co_LTD = 0x0919,
    [Description("Celex LED Technology Ltd.")]
    Celex_LED_Technology_Ltd = 0x091A,
    [Description("Krislite Pte. Ltd.")]
    Krislite_Pte_Ltd = 0x091B,
    [Description("Wipro Enterprises Private Limited.")]
    Wipro_Enterprises_Private_Limited = 0x091C,
    [Description("TouchPlate Technologies Inc.")]
    TouchPlate_Technologies_Inc = 0x091D,
    [Description("Vanilla Internet Ltd")]
    Vanilla_Internet_Ltd = 0x091E,
    [Description("Yaham Recience Technology Co,. ltd.")]
    Yaham_Recience_Technology_Co_ltd = 0x091F,
    [Description("Vexica Technology Limited")]
    Vexica_Technology_Limited = 0x0920,
    [Description("Guangzhou mengyi stage lighting equipment co., LTD.")]
    Guangzhou_mengyi_stage_lighting_equipment_co_LTD = 0x0921,
    [Description("von Gaisberg Engineering")]
    von_Gaisberg_Engineering = 0x0922,
    [Description("Hangzhou Roleds Lighting System Co., Ltd.")]
    Hangzhou_Roleds_Lighting_System_Co_Ltd = 0x0923,
    [Description("Guangzhou Crolighting CO., LTD")]
    Guangzhou_Crolighting_CO_LTD = 0x0924,
    [Description("Guangzhou Aiweidy Lighting Acoustics Equipment Co.,Ltd.")]
    Guangzhou_Aiweidy_Lighting_Acoustics_Equipment_Co_Ltd = 0x0925,
    [Description("Elumeros Lighting Limited")]
    Elumeros_Lighting_Limited = 0x0926,
    [Description("Guangzhou Mingying Electronic Technology Co., Ltd.")]
    Guangzhou_Mingying_Electronic_Technology_Co_Ltd = 0x0927,
    [Description("Chaostreff Backnang e.V.")]
    Chaostreff_Backnang_eV = 0x0928,
    [Description("UPlight stage equipment(GZ) CO., Ltd.")]
    UPlight_stage_equipment_GZ_CO_Ltd = 0x0929,
    [Description("Unitech Digital Media srl")]
    Unitech_Digital_Media_srl = 0x092A,
    [Description("Guangzhou Lightful Stage Lighting&Sound Equipment Co,.Ltd.")]
    Guangzhou_Lightful_Stage_Lighting_and_Sound_Equipment_Co_Ltd = 0x092B,
    [Description("Guangzhou Chaoran Computer Co., Ltd.")]
    Guangzhou_Chaoran_Computer_Co_Ltd = 0x092C,
    [Description("LG Electronics")]
    LG_Electronics = 0x092D,
    [Description("YouEasy (Dongguan) Electronics Technology Co.,Ltd")]
    YouEasy_Dongguan_Electronics_Technology_Co_Ltd = 0x092E,
    [Description("Guangzhou Shinelight Stage Equipment Factory")]
    Guangzhou_Shinelight_Stage_Equipment_Factory = 0x092F,
    [Description("jiaozuo shengguang film &equipment Co. Ltd")]
    jiaozuo_shengguang_film_and_equipment_Co_Ltd = 0x0930,
    [Description("Cristal Controles")]
    Cristal_Controles = 0x0931,
    [Description("GUANGZHOU BORAY ELECTRON CO.,LTD")]
    GUANGZHOU_BORAY_ELECTRON_CO_LTD = 0x0932,
    [Description("Beyond Lighting WLL")]
    Beyond_Lighting_WLL = 0x0933,
    [Description("Zenopix Electronic Limited Company")]
    Zenopix_Electronic_Limited_Company = 0x0934,
    [Description("Guangzhou Huadu District Richa Lighting Equipment Factory")]
    Guangzhou_Huadu_District_Richa_Lighting_Equipment_Factory = 0x0935,
    [Description("AquaTronic")]
    AquaTronic = 0x0936,
    [Description("Huizhou Zhonghan Electronic Technology Co., Ltd")]
    Huizhou_Zhonghan_Electronic_Technology_Co_Ltd = 0x0937,
    [Description("Guangzhou Vanray Lighting Equipment CO.,Ltd.")]
    Guangzhou_Vanray_Lighting_Equipment_CO_Ltd = 0x0938,
    [Description("Edelmann Electronics")]
    Edelmann_Electronics = 0x0939,
    [Description("HDT impex s.r.o.")]
    HDT_impex_sro = 0x093A,
    [Description("Guangzhou Hongmingwei Stage Lighting Co., Ltd.")]
    Guangzhou_Hongmingwei_Stage_Lighting_Co_Ltd = 0x093B,
    [Description("Sichuan Hushan Electric Co. Ltd")]
    Sichuan_Hushan_Electric_Co_Ltd = 0x093D,
    [Description("Chengdu Jian Yi Technology Co., Ltd.")]
    Chengdu_Jian_Yi_Technology_Co_Ltd = 0x093E,
    [Description("Guangzhou Julong Platform Lighting Equipment Factory")]
    Guangzhou_Julong_Platform_Lighting_Equipment_Factory = 0x093F,
    [Description("Shenzhen CreateLED Electronics Co., Ltd")]
    Shenzhen_CreateLED_Electronics_Co_Ltd = 0x0940,
    [Description("Shenzen Zhuoyang Intelligent Technology Co., Ltd.")]
    Shenzen_Zhuoyang_Intelligent_Technology_Co_Ltd = 0x0941,
    [Description("Showjockey Technology Co., Ltd")]
    Showjockey_Technology_Co_Ltd = 0x0942,
    [Description("Guangzhou Guangying Optoelectronics Co., Ltd")]
    Guangzhou_Guangying_Optoelectronics_Co_Ltd = 0x0943,
    [Description("Guangzhou Lighting Cosmos Optoelectronics Technology Co., Ltd.")]
    Guangzhou_Lighting_Cosmos_Optoelectronics_Technology_Co_Ltd = 0x0944,
    [Description("Guangzhou Lin Xiang Stage Lighting Equipment CO.,LTD")]
    Guangzhou_Lin_Xiang_Stage_Lighting_Equipment_CO_LTD = 0x0945,
    [Description("TBE Srl")]
    TBE_Srl = 0x0946,
    [Description("Shenzhen MOSO Electronics Technology Co., Ltd")]
    Shenzhen_MOSO_Electronics_Technology_Co_Ltd = 0x0947,
    [Description("Wisconsin Lighting Lab, Inc. (WiLL)")]
    Wisconsin_Lighting_Lab_Inc_WiLL = 0x0948,
    [Description("Shenzhen Jiuzhou Optoelectronic Technology")]
    Shenzhen_Jiuzhou_Optoelectronic_Technology = 0x0949,
    [Description("Funovation, Inc")]
    Funovation_Inc = 0x094A,
    [Description("Invisua Lighting BV")]
    Invisua_Lighting_BV = 0x094B,
    [Description("Shenzhen Xiezhen Electronics Co., Ltd.")]
    Shenzhen_Xiezhen_Electronics_Co_Ltd = 0x094C,
    [Description("Quantum Theory")]
    Quantum_Theory = 0x094D,
    [Description("Myostat Motion Control")]
    Myostat_Motion_Control = 0x094E,
    [Description("Creative Integration Studio")]
    Creative_Integration_Studio = 0x094F,
    [Description("Pure Effects")]
    Pure_Effects = 0x0950,
    [Description("Guangzhou GTD Lighting Technology Co., Ltd")]
    Guangzhou_GTD_Lighting_Technology_Co_Ltd = 0x0951,
    [Description("Guangzhou Sunway Entertainment Equipment Co., Ltd.")]
    Guangzhou_Sunway_Entertainment_Equipment_Co_Ltd = 0x0952,
    [Description("Boumakers Techniek")]
    Boumakers_Techniek = 0x0953,
    [Description("Ledtop Visual Ltd.")]
    Ledtop_Visual_Ltd = 0x0954,
    [Description("8lightspace limited")]
    _8lightspace_limited = 0x0955,
    [Description("Expromo Europe A/S")]
    Expromo_Europe_AS = 0x0956,
    [Description("White Light Ltd")]
    White_Light_Ltd = 0x0957,
    [Description("Illum Technology LLC (previously Verde Designs, Inc.)")]
    Illum_Technology_LLC = 0x0958,
    [Description("Urbs Lighting, LLC")]
    Urbs_Lighting_LLC = 0x0959,
    [Description("kLabs Research UK")]
    kLabs_Research_UK = 0x095A,
    [Description("Wuhan Zhongtian Jiaye Mechanical and Electrical Engineering Co. LTD")]
    Wuhan_Zhongtian_Jiaye_Mechanical_and_Electrical_Engineering_Co_LTD = 0x095B,
    [Description("Thomas Neumann Licht und Tontechnik")]
    Thomas_Neumann_Licht_und_Tontechnik = 0x095C,
    [Description("Silver Curve Ltd")]
    Silver_Curve_Ltd = 0x095D,
    [Description("Hondel Lighting Limited")]
    Hondel_Lighting_Limited = 0x095E,
    [Description("Elaborated Networks GmbH")]
    Elaborated_Networks_GmbH = 0x095F,
    [Description("Fineline Solutions Ltd.")]
    Fineline_Solutions_Ltd = 0x0960,
    [Description("Delight Lighting")]
    Delight_Lighting = 0x0961,
    [Description("Finland Lighting Oy")]
    Finland_Lighting_Oy = 0x0962,
    [Description("Foshan Sololighting Technology Co., Ltd")]
    Foshan_Sololighting_Technology_Co_Ltd = 0x0963,
    [Description("Inventions Guité Inc.")]
    Inventions_Guite_Inc = 0x0964,
    [Description("Fontana Fountains")]
    Fontana_Fountains = 0x0965,
    [Description("Nocturne Technologies GmbH")]
    Nocturne_Technologies_GmbH = 0x0966,
    [Description("Arcus Licht- und Praesentationstechnik GmbH")]
    Arcus_Licht_und_Praesentationstechnik_GmbH = 0x0967,
    [Description("Guangzhou Beyond Lighting Co., Limited.")]
    Guangzhou_Beyond_Lighting_Co_Limited = 0x0968,
    [Description("VCS Vision Control Solutions GmbH")]
    VCS_Vision_Control_Solutions_GmbH = 0x0969,
    [Description("Primeview Global")]
    Primeview_Global = 0x096A,
    [Description("Guangzhou Nebula Stage Lighting Equipment Co., Ltd")]
    Guangzhou_Nebula_Stage_Lighting_Equipment_Co_Ltd = 0x096C,
    [Description("Guangzhou Xin Yilong Stage Lighting Equipment Co., Limited")]
    Guangzhou_Xin_Yilong_Stage_Lighting_Equipment_Co_Limited = 0x096D,
    [Description("Calvitia Limited")]
    Calvitia_Limited = 0x096E,
    [Description("Shenzhen showho technolgy co.,ltd")]
    Shenzhen_showho_technolgy_co_ltd = 0x096F,
    [Description("Aurum Engineering GmbH")]
    Aurum_Engineering_GmbH = 0x0970,
    [Description("Plura Europe GmbH")]
    Plura_Europe_GmbH = 0x0971,
    [Description("Holochrom GmbH")]
    Holochrom_GmbH = 0x0972,
    [Description("Guangzhou Eagle Wei Photoelectric Technology Co., Ltd.")]
    Guangzhou_Eagle_Wei_Photoelectric_Technology_Co_Ltd = 0x0973,
    [Description("Marumo Electric Co., Ltd.")]
    Marumo_Electric_Co_Ltd = 0x0974,
    [Description("KB Design")]
    KB_Design = 0x0975,
    [Description("Axion Lighting LLC")]
    Axion_Lighting_LLC = 0x0976,
    [Description("Guangzhou HuaYong Intelligent Technology Co., Ltd.")]
    Guangzhou_HuaYong_Intelligent_Technology_Co_Ltd = 0x0977,
    [Description("LE Veranstaltungstechnik")]
    LE_Veranstaltungstechnik = 0x0978,
    [Description("Shanghai Arex Electronics Co., Ltd.")]
    Shanghai_Arex_Electronics_Co_Ltd = 0x0979,
    [Description("Teamboyce Limited")]
    Teamboyce_Limited = 0x097A,
    [Description("Guangzhou Kimu Stage Lighting Equipment Co.,Ltd")]
    Guangzhou_Kimu_Stage_Lighting_Equipment_Co_Ltd = 0x097B,
    [Description("Brink Electronics")]
    Brink_Electronics = 0x097D,
    [Description("Guangzhou Deyi Lighting Co., Ltd.")]
    Guangzhou_Deyi_Lighting_Co_Ltd = 0x097E,
    [Description("RaumZeitLabor e.V.")]
    RaumZeitLabor_eV = 0x097F,
    [Description("Moog Animatics")]
    Moog_Animatics = 0x0980,
    [Description("Luxam, Ltd.")]
    Luxam_Ltd = 0x0981,
    [Description("AC Entertainment Products Ltd.")]
    AC_Entertainment_Products_Ltd = 0x0982,
    [Description("S Squared Innovations Inc.")]
    S_Squared_Innovations_Inc = 0x0983,
    [Description("Laserworld AG")]
    Laserworld_AG = 0x0984,
    [Description("ROE Visual Co. Ltd.")]
    ROE_Visual_Co_Ltd = 0x0986,
    [Description("mathertel.de")]
    mathertel_de = 0x0987,
    [Description("Wahlberg Motion Design")]
    Wahlberg_Motion_Design = 0x0988,
    [Description("YeGrin Liteworks")]
    YeGrin_Liteworks = 0x0989,
    [Description("DongGuan JuYang Electric Co., Ltd")]
    DongGuan_JuYang_Electric_Co_Ltd = 0x098A,
    [Description("Glow Motion Technologies, LLC.")]
    Glow_Motion_Technologies_LLC = 0x098B,
    [Description("Shenzhen Longrich Energy Sources Technology Co., Ltd.")]
    Shenzhen_Longrich_Energy_Sources_Technology_Co_Ltd = 0x098C,
    [Description("Batmink Ltd.")]
    Batmink_Ltd = 0x098D,
    [Description("Ecosense Lighting Inc")]
    Ecosense_Lighting_Inc = 0x098E,
    [Description("Digital Sputnik Lighting")]
    Digital_Sputnik_Lighting = 0x098F,
    [Description("Stagelight Holding")]
    Stagelight_Holding = 0x0990,
    [Description("Guangdong Pomelo Photoelectric Equipment Co., Ltd")]
    Guangdong_Pomelo_Photoelectric_Equipment_Co_Ltd = 0x0991,
    [Description("Guangzhou Fengyi Stage Lighting Equipment Co., Ltd.")]
    Guangzhou_Fengyi_Stage_Lighting_Equipment_Co_Ltd = 0x0992,
    [Description("Shenzhen Trigger digital Technology Co., LTD")]
    Shenzhen_Trigger_digital_Technology_Co_LTD = 0x0993,
    [Description("Shenoy Studio Lighting Systems")]
    Shenoy_Studio_Lighting_Systems = 0x0994,
    [Description("Rasha Professional")]
    Rasha_Professional = 0x0995,
    [Description("CCI Power Supplies, LLC")]
    CCI_Power_Supplies_LLC = 0x0996,
    [Description("Star Iluminacao Computadorizada LTDA")]
    Star_Iluminacao_Computadorizada_LTDA = 0x0997,
    [Description("Spaker")]
    Spaker = 0x0998,
    [Description("Concept Smoke Systems Ltd.")]
    Concept_Smoke_Systems_Ltd = 0x0999,
    [Description("Aixz International (S)")]
    Aixz_International_S = 0x099A,
    [Description("Luminoscape Lighting Limited")]
    Luminoscape_Lighting_Limited = 0x099B,
    [Description("Ray Bright Technologies")]
    Ray_Bright_Technologies = 0x099C,
    [Description("Frenexport SPA")]
    Frenexport_SPA = 0x099D,
    [Description("LLC Lighting Technologies production")]
    LLC_Lighting_Technologies_production = 0x099E,
    [Description("Osten Lighting")]
    Osten_Lighting = 0x099F,
    [Description("Rnet Lighting Technology Limited")]
    Rnet_Lighting_Technology_Limited = 0x09A0,
    [Description("Veranstaltungstechnik König")]
    Veranstaltungstechnik_Koenig = 0x09A1,
    [Description("Fountain People")]
    Fountain_People = 0x09A2,
    [Description("Shenzhen Lightlink Display Technology Co., Ltd")]
    Shenzhen_Lightlink_Display_Technology_Co_Ltd = 0x09A3,
    [Description("Brighter Lighting Sp. z.o.o.")]
    Brighter_Lighting_Sp_zoo = 0x09A4,
    [Description("Prolight Concepts Ltd.")]
    Prolight_Concepts_Ltd = 0x09A5,
    [Description("TourPro Lighting Company")]
    TourPro_Lighting_Company = 0x09A6,
    [Description("Foshan Xinzhijie Optoelectronics Co., Ltd.")]
    Foshan_Xinzhijie_Optoelectronics_Co_Ltd = 0x09A7,
    [Description("Guangzhou Longman Optoelectronics Co., Ltd.")]
    Guangzhou_Longman_Optoelectronics_Co_Ltd = 0x09A8,
    [Description("Rushstage Show Lighting Limited")]
    Rushstage_Show_Lighting_Limited = 0x09AA,
    [Description("Dongguan Ensure Electronic Technology Co., LTD")]
    Dongguan_Ensure_Electronic_Technology_Co_LTD = 0x09AD,
    [Description("Robert Juliat")]
    Robert_Juliat = 0x09AE,
    [Description("Autotech Co.")]
    Autotech_Co = 0x09AF,
    [Description("Luminii")]
    Luminii = 0x09B0,
    [Description("Shenzhen Lianxinke Microelectronics Co., Ltd")]
    Shenzhen_Lianxinke_Microelectronics_Co_Ltd = 0x09B1,
    [Description("Guangzhou Hedong Electronics Co., LTD")]
    Guangzhou_Hedong_Electronics_Co_LTD = 0x09B2,
    [Description("Aquatique Show Int.")]
    Aquatique_Show_Int = 0x09B3,
    [Description("Brompton Technology Ltd.")]
    Brompton_Technology_Ltd = 0x09B4,
    [Description("XBlack Visual Products")]
    XBlack_Visual_Products = 0x09B5,
    [Description("Second String Studios")]
    Second_String_Studios = 0x09B6,
    [Description("inCon-trol water systems")]
    inCon_trol_water_systems = 0x09B7,
    [Description("Prolites S.A.L.")]
    Prolites_SAL = 0x09B8,
    [Description("Mikkelsen Innovasjon")]
    Mikkelsen_Innovasjon = 0x09B9,
    [Description("Supervoimed OU")]
    Supervoimed_OU = 0x09BA,
    [Description("Guangzhou Yiyi Technology Co., Ltd.")]
    Guangzhou_Yiyi_Technology_Co_Ltd = 0x09BB,
    [Description("Shenzhen Zhongbo Photoelectric Co., Ltd")]
    Shenzhen_Zhongbo_Photoelectric_Co_Ltd = 0x09BD,
    [Description("Arctos Showlasertechnik GmbH")]
    Arctos_Showlasertechnik_GmbH = 0x09BE,
    [Description("Guangzhou Rainbow Lighting Equipment CO.,LTD")]
    Guangzhou_Rainbow_Lighting_Equipment_CO_LTD = 0x09C0,
    [Description("Argetron Elektrik Elektronik Organizasyon Gida San. ve Dis Tic. Ltd. Sti.")]
    Argetron_Elektrik_Elektronik_Organizasyon_Gida_San_ve_Dis_Tic_Ltd_Sti = 0x09C1,
    [Description("Guangzhou Mingjing Technology Co., Ltd.")]
    Guangzhou_Mingjing_Technology_Co_Ltd = 0x09C2,
    [Description("Velleman nv")]
    Velleman_nv = 0x09C3,
    [Description("Guangzhou XinHuang Industrial Co., Ltd.")]
    Guangzhou_XinHuang_Industrial_Co_Ltd = 0x09C4,
    [Description("Photon Manufacturing")]
    Photon_Manufacturing = 0x09C6,
    [Description("ShoCobra")]
    ShoCobra = 0x09C7,
    [Description("Crystal Fountains Inc.")]
    Crystal_Fountains_Inc = 0x09C8,
    [Description("Motomuto Aps")]
    Motomuto_Aps = 0x09CC,
    [Description("Guangzhou Wincode Optronics Co., Limited")]
    Guangzhou_Wincode_Optronics_Co_Limited = 0x09CF,
    [Description("Luminar Enterprises")]
    Luminar_Enterprises = 0x09D0,
    [Description("Environmental Lights")]
    Environmental_Lights = 0x09D1,
    [Description("Shenzhen Siwelo Technology Co., LTD")]
    Shenzhen_Siwelo_Technology_Co_LTD = 0x09D2,
    [Description("WLPS Wodielite Production Services")]
    WLPS_Wodielite_Production_Services = 0x09D3,
    [Description("Guangzhou Yilaiming Photoelectric Technology Co., Ltd")]
    Guangzhou_Yilaiming_Photoelectric_Technology_Co_Ltd = 0x09D4,
    [Description("Shenzhen ImagineVision Technology Limited")]
    Shenzhen_ImagineVision_Technology_Limited = 0x09D5,
    [Description("Mittomakers")]
    Mittomakers = 0x09D6,
    [Description("Unilumin Group")]
    Unilumin_Group = 0x09D7,
    [Description("Pioneer Lighting Solutions India Pvt Ltd")]
    Pioneer_Lighting_Solutions_India_Pvt_Ltd = 0x09D8,
    [Description("Froggys Fog")]
    Froggys_Fog = 0x09DC,
    [Description("Planet Innovation Products Inc")]
    Planet_Innovation_Products_Inc = 0x09DD,
    [Description("Matthias Bauch Software")]
    Matthias_Bauch_Software = 0x09DE,
    [Description("Beiijing Keyi Starlight Technology Co., Ltd.")]
    Beiijing_Keyi_Starlight_Technology_Co_Ltd = 0x09E0,
    [Description("Powerland Technology Inc.")]
    Powerland_Technology_Inc = 0x09E3,
    [Description("Starway")]
    Starway = 0x09E9,
    [Description("Suzhou Pinzong Electronic Technology, CO.,Ltd")]
    Suzhou_Pinzong_Electronic_Technology_CO_Ltd = 0x09EE,
    [Description("Andrea Croce")]
    Andrea_Croce = 0x09EF,
    [Description("Veranstaltungstechnik Löwe")]
    Veranstaltungstechnik_Loewe = 0x09F6,
    [Description("UberDisplays")]
    UberDisplays = 0x09F8,
    [Description("deskontrol electronics")]
    deskontrol_electronics = 0x09FC,
    [Description("Star-Reach Corporation")]
    Star_Reach_Corporation = 0x0A01,
    [Description("AAA-LUX")]
    AAA_LUX = 0x0AAA,
    [Description("SmartDC Inc.")]
    SmartDC_Inc = 0x0D0C,
    [Description("DMX Engineering LLC")]
    DMX_Engineering_LLC = 0x0D0E,
    [Description("U-Tech Technology Co., Ltd.")]
    U_Tech_Technology_Co_Ltd = 0x0FB4,
    [Description("GENIO DA LAMPADA DE LED LTDA")]
    GENIO_DA_LAMPADA_DE_LED_LTDA = 0x1001,
    [Description("Zhuhai Bincolor Electronic Technology Co., Ltd.")]
    Zhuhai_Bincolor_Electronic_Technology_Co_Ltd = 0x1112,
    [Description("SiliconCore Technology, Inc.")]
    SiliconCore_Technology_Inc = 0x1113,
    [Description("Seekway Technology Limited")]
    Seekway_Technology_Limited = 0x1200,
    [Description("PRICOM Design")]
    PRICOM_Design = 0x1201,
    [Description("Ushio Lighting, Inc.")]
    Ushio_Lighting_Inc = 0x1202,
    [Description("Movecat GmbH")]
    Movecat_GmbH = 0x1203,
    [Description("ARES s.r.l. - Socio Unico")]
    ARES_srl_Socio_Unico = 0x1204,
    [Description("Carbon Lighting Limited")]
    Carbon_Lighting_Limited = 0x1205,
    [Description("Hangel Technology Co., Ltd.")]
    Hangel_Technology_Co_Ltd = 0x1206,
    [Description("BSK Networks GbR")]
    BSK_Networks_GbR = 0x1207,
    [Description("Nuvolight GmbH & Co KG")]
    Nuvolight_GmbH_and_Co_KG = 0x1208,
    [Description("Philippe Bergeron Lights")]
    Philippe_Bergeron_Lights = 0x1209,
    [Description("Bulldog Lighting and Events, Inc.")]
    Bulldog_Lighting_and_Events_Inc = 0x120A,
    [Description("Brilliant Stages Ltd.")]
    Brilliant_Stages_Ltd = 0x120B,
    [Description("Shanxi Tian Gong Sheng Optoelectronic Equipment Technology Co.")]
    Shanxi_Tian_Gong_Sheng_Optoelectronic_Equipment_Technology_Co = 0x120C,
    [Description("Recrealab")]
    Recrealab = 0x1211,
    [Description("HPL Light Company")]
    HPL_Light_Company = 0x1212,
    [Description("Luís Alberto Ribeiro")]
    Luis_Alberto_Ribeiro = 0x121E,
    [Description("SAGITTER-SDJ-Proel")]
    SAGITTER_SDJ_Proel = 0x1221,
    [Description("SM International")]
    SM_International = 0x1222,
    [Description("Guangzhou Magic Technology Co., Ltd.")]
    Guangzhou_Magic_Technology_Co_Ltd = 0x122A,
    [Description("Konvergens AS")]
    Konvergens_AS = 0x1230,
    [Description("ESTA")]
    ESTA_1234 = 0x1234,
    [Description("Tirso Lighting")]
    Tirso_Lighting = 0x1238,
    [Description("Arman Nurzhanov")]
    Arman_Nurzhanov = 0x123C,
    [Description("Canary Yellow Applications")]
    Canary_Yellow_Applications = 0x1240,
    [Description("Griffin Lighting Solutions Inc.")]
    Griffin_Lighting_Solutions_Inc = 0x1254,
    [Description("Dongguan Xuancaixin Optoelectronic Technology Co., Ltd.")]
    Dongguan_Xuancaixin_Optoelectronic_Technology_Co_Ltd = 0x125A,
    [Description("Koizumi Lighting Singapore Pte. Ltd.")]
    Koizumi_Lighting_Singapore_Pte_Ltd = 0x125E,
    [Description("Frontside Technology Services")]
    Frontside_Technology_Services = 0x1268,
    [Description("Pravdin Vitalii Fedotovych FOP")]
    Pravdin_Vitalii_Fedotovych_FOP = 0x126C,
    [Description("Meros Inc")]
    Meros_Inc = 0x1272,
    [Description("Guangzhou Yufeng Optoelectronic Equipment Co., Ltd.")]
    Guangzhou_Yufeng_Optoelectronic_Equipment_Co_Ltd = 0x127C,
    [Description("Symphony Interactive Inc")]
    Symphony_Interactive_Inc = 0x127E,
    [Description("Simplyworks GmbH Bühnen- & Medientechnik")]
    Simplyworks_GmbH_Buehnen_and_Medientechnik = 0x128E,
    [Description("Agora International")]
    Agora_International = 0x1298,
    [Description("Novoshine Semiconductor Technology Co., Ltd.")]
    Novoshine_Semiconductor_Technology_Co_Ltd = 0x12B0,
    [Description("Federico Strumia")]
    Federico_Strumia = 0x12B2,
    [Description("Appotronics Corporation Limited")]
    Appotronics_Corporation_Limited = 0x12C4,
    [Description("Newlab S.r.l.")]
    Newlab_Srl = 0x12DA,
    [Description("Luxlight Skandinavien AB")]
    Luxlight_Skandinavien_AB = 0x12E0,
    [Description("Kolberg Percussion GmbH")]
    Kolberg_Percussion_GmbH = 0x12EA,
    [Description("Lumiartecnia Internacional")]
    Lumiartecnia_Internacional = 0x12F0,
    [Description("Stage Services Ltd. / Optikinetics Limited")]
    Stage_Services_Ltd = 0x12F4,
    [Description("Hollywood Rentals LLC")]
    Hollywood_Rentals_LLC = 0x12FA,
    [Description("City Design S.p.A.")]
    City_Design_SpA = 0x12FE,
    [Description("Blossom Communications Corp.")]
    Blossom_Communications_Corp = 0x131E,
    [Description("Raven Systems Design, Inc.")]
    Raven_Systems_Design_Inc = 0x1337,
    [Description("VT-Control")]
    VT_Control = 0x134D,
    [Description("Ingenieurbuero Stahlkopf")]
    Ingenieurbuero_Stahlkopf = 0x1370,
    [Description("Smartpark Creative Solutions")]
    Smartpark_Creative_Solutions = 0x13AE,
    [Description("BE IN Control, LLC")]
    BE_IN_Control_LLC = 0x144C,
    [Description("ASTEL d.o.o.")]
    ASTEL_doo = 0x145E,
    [Description("SEIKO Epson Corporation")]
    SEIKO_Epson_Corporation = 0x1460,
    [Description("HUMAL Elektroonika OU")]
    HUMAL_Elektroonika_OU = 0x1464,
    [Description("ORVIT Entertainment Inc.")]
    ORVIT_Entertainment_Inc = 0x1489,
    [Description("Grid Show Systems Inc.")]
    Grid_Show_Systems_Inc = 0x1490,
    [Description("Intense Lighting, LLC")]
    Intense_Lighting_LLC = 0x14A0,
    [Description("Zaklad Elektroniczny AGAT s.c.")]
    Zaklad_Elektroniczny_AGAT_sc = 0x14AC,
    [Description("Artixium France SAS")]
    Artixium_France_SAS = 0x1501,
    [Description("v2 Lighting Group, Inc.")]
    v2_Lighting_Group_Inc = 0x1506,
    [Description("LC Handels GmbH")]
    LC_Handels_GmbH = 0x1507,
    [Description("TommyDMX")]
    TommyDMX = 0x1508,
    [Description("ACASS SYSTEMS LLC")]
    ACASS_SYSTEMS_LLC = 0x150C,
    [Description("SHOW DOUTOR - SERVIÇOS TÉCNICOS PARA ESPECTÁCULOS E EVENTOS, LDA")]
    SHOW_DOUTOR_SERVICOS_TECNICOS_PARA_ESPECTACULOS_E_EVENTOS_LDA = 0x1527,
    [Description("SHOWTACLE Ltd.")]
    SHOWTACLE_Ltd = 0x152A,
    [Description("Fire & Magic")]
    Fire_and_Magic = 0x154E,
    [Description("Shenzhen Dazhi Optoelectronic Display Technology Co., Ltd.")]
    Shenzhen_Dazhi_Optoelectronic_Display_Technology_Co_Ltd = 0x158D,
    [Description("GuangZhou MCSWE Technologies, INC")]
    GuangZhou_MCSWE_Technologies_INC = 0x15A0,
    [Description("FEIMEX")]
    FEIMEX = 0x15A2,
    [Description("Music & Lights S.r.l.")]
    Music_and_Lights_Srl = 0x15D0,
    [Description("techKnow Design Ltd.")]
    techKnow_Design_Ltd = 0x161A,
    [Description("LEDsistem Teknolojileri Tic. Ltd. Sti.")]
    LEDsistem_Teknolojileri_Tic_Ltd_Sti = 0x1626,
    [Description("Dynamic Visual Solutions LLC")]
    Dynamic_Visual_Solutions_LLC = 0x1627,
    [Description("Nerd's Meter")]
    Nerds_Meter = 0x162A,
    [Description("Exteria")]
    Exteria = 0x1688,
    [Description("awaptec GmbH")]
    awaptec_GmbH = 0x1690,
    [Description("Audio Effetti Srl")]
    Audio_Effetti_Srl = 0x16A0,
    [Description("Electrone Americas Ltd. Co.")]
    Electrone_Americas_Ltd_Co = 0x16AE,
    [Description("Traxon Technologies Ltd.")]
    Traxon_Technologies_Ltd = 0x16DC,
    [Description("Aboutshow Color Light Co., LTD")]
    Aboutshow_Color_Light_Co_LTD = 0x16E4,
    [Description("Lighting Luna Co., Ltd.")]
    Lighting_Luna_Co_Ltd = 0x16EC,
    [Description("ARTBOX")]
    ARTBOX = 0x1701,
    [Description("Serva Transport Systems GmbH")]
    Serva_Transport_Systems_GmbH = 0x170E,
    [Description("Kezun Stage Lighting Equipment Co., Ltd.")]
    Kezun_Stage_Lighting_Equipment_Co_Ltd = 0x170F,
    [Description("LYTE Lighting Kft.")]
    LYTE_Lighting_Kft = 0x1713,
    [Description("Nordgas SNe-lightingsystem")]
    Nordgas_SNe_lightingsystem = 0x174E,
    [Description("Yuesheng International Limited")]
    Yuesheng_International_Limited = 0x1750,
    [Description("ASG Design Services")]
    ASG_Design_Services = 0x17E8,
    [Description("AXN Systems")]
    AXN_Systems = 0x17FA,
    [Description("Guangzhou Jinye Electronic Technology Co., Ltd.")]
    Guangzhou_Jinye_Electronic_Technology_Co_Ltd = 0x1808,
    [Description("Rotolight")]
    Rotolight = 0x1809,
    [Description("Guangdong Longjoin Optoelectronics Technology Co. Ltd.")]
    Guangdong_Longjoin_Optoelectronics_Technology_Co_Ltd = 0x180A,
    [Description("Light stream")]
    Light_stream = 0x180B,
    [Description("Icon Lighting Inc.")]
    Icon_Lighting_Inc = 0x1830,
    [Description("Smoke Factory GmbH")]
    Smoke_Factory_GmbH = 0x1871,
    [Description("Super-Can Industry Growing Co. Ltd.")]
    Super_Can_Industry_Growing_Co_Ltd = 0x1872,
    [Description("Zhongshan Wellmake Electronic Technology Co., Ltd.")]
    Zhongshan_Wellmake_Electronic_Technology_Co_Ltd = 0x1873,
    [Description("GUANZHOU KAVON STAGE EQUIPMENT CO., LTD.")]
    GUANZHOU_KAVON_STAGE_EQUIPMENT_CO_LTD = 0x1888,
    [Description("Kim Min Seok")]
    Kim_Min_Seok = 0x188A,
    [Description("Triple E Ltd")]
    Triple_E_Ltd = 0x1896,
    [Description("Steadfast Technology")]
    Steadfast_Technology = 0x18A6,
    [Description("ModulAir Design B.V.")]
    ModulAir_Design_BV = 0x18C0,
    [Description("Cinema Balloons Kft.")]
    Cinema_Balloons_Kft = 0x18FC,
    [Description("ADJ Products LLC")]
    ADJ_Products_LLC = 0x1900,
    [Description("Zhongshan Hiline Electronics Co., Ltd.")]
    Zhongshan_Hiline_Electronics_Co_Ltd = 0x1901,
    [Description("STAGEVision tech")]
    STAGEVision_tech = 0x1902,
    [Description("Creetiv Technology Co., Ltd.")]
    Creetiv_Technology_Co_Ltd = 0x190E,
    [Description("Steve Sound")]
    Steve_Sound = 0x1920,
    [Description("Solid State Luminaires")]
    Solid_State_Luminaires = 0x1938,
    [Description("Jean-Marie Farges")]
    Jean_Marie_Farges = 0x193E,
    [Description("Ikan International, LLC")]
    Ikan_International_LLC = 0x1941,
    [Description("AMAV Event Solutions Inc")]
    AMAV_Event_Solutions_Inc = 0x1953,
    [Description("Caligri GmbH")]
    Caligri_GmbH = 0x1956,
    [Description("Yuyao Lishuai Film and Television Equipment Co., Ltd.")]
    Yuyao_Lishuai_Film_and_Television_Equipment_Co_Ltd = 0x195F,
    [Description("Nineteen Sixtyone Limited")]
    Nineteen_Sixtyone_Limited = 0x1961,
    [Description("PLS Electronics Ltd.")]
    PLS_Electronics_Ltd = 0x1998,
    [Description("Djip Co Industries")]
    Djip_Co_Industries = 0x19A7,
    [Description("Stage Audio Works")]
    Stage_Audio_Works = 0x19B3,
    [Description("Duralamp S.p.A.")]
    Duralamp_SpA = 0x19B9,
    [Description("Guangzhou Xinzhijie Photoelectric Co., Ltd.")]
    Guangzhou_Xinzhijie_Photoelectric_Co_Ltd = 0x19BA,
    [Description("Panalux Ltd.")]
    Panalux_Ltd = 0x19BB,
    [Description("Newtone AS")]
    Newtone_AS = 0x19BC,
    [Description("DekoBokoTech LLC")]
    DekoBokoTech_LLC = 0x19D1,
    [Description("TPK Optoelectronic Tech Co., Ltd.")]
    TPK_Optoelectronic_Tech_Co_Ltd = 0x19D7,
    [Description("Illusion Universe Co. Ltd.")]
    Illusion_Universe_Co_Ltd = 0x19E0,
    [Description("CEZOS Spolka z ograniczona odpowiedzialnoscia, sp.k.")]
    CEZOS_Spolka_z_ograniczona_odpowiedzialnoscia_sp_k = 0x19F8,
    [Description("LIGEO GmbH")]
    LIGEO_GmbH = 0x1A00,
    [Description("Del Innovation Design Inc.")]
    Del_Innovation_Design_Inc = 0x1A01,
    [Description("Cineo Lighting")]
    Cineo_Lighting = 0x1A0D,
    [Description("WADAK GmbH")]
    WADAK_GmbH = 0x1A16,
    [Description("ValDim Waterfountains Ltd.")]
    ValDim_Waterfountains_Ltd = 0x1A1A,
    [Description("Red Lighting s.r.l.")]
    Red_Lighting_srl = 0x1A3D,
    [Description("StageMatter")]
    StageMatter = 0x1A46,
    [Description("Hangzhou Shixu Digital Technology Co., Ltd.")]
    Hangzhou_Shixu_Digital_Technology_Co_Ltd = 0x1A55,
    [Description("Wuxi Seastar Lighting Co.,Ltd.")]
    Wuxi_Seastar_Lighting_Co_Ltd = 0x1A58,
    [Description("Manabu Katoh")]
    Manabu_Katoh = 0x1A82,
    [Description("Visiolite LLC")]
    Visiolite_LLC = 0x1A85,
    [Description("Calle Lindkvist")]
    Calle_Lindkvist = 0x1A97,
    [Description("Gigacolor technology Co., Ltd.")]
    Gigacolor_technology_Co_Ltd = 0x1AAF,
    [Description("Jonas Rüter")]
    Jonas_Rueter = 0x1AE2,
    [Description("TMB")]
    TMB = 0x1AFA,
    [Description("Shenzhen ZMO Information Technology Co., Ltd.")]
    Shenzhen_ZMO_Information_Technology_Co_Ltd = 0x1AFD,
    [Description("Spherical Goat")]
    Spherical_Goat = 0x1B03,
    [Description("Guangdong Jingran Lighting Control Technology Co., Ltd.")]
    Guangdong_Jingran_Lighting_Control_Technology_Co_Ltd = 0x1B0C,
    [Description("Guangzhou Bojiang Optoelectronics Co., Ltd.")]
    Guangzhou_Bojiang_Optoelectronics_Co_Ltd = 0x1B6F,
    [Description("Guangzhou Jingran Intelligent Technology Co., Ltd.")]
    Guangzhou_Jingran_Intelligent_Technology_Co_Ltd = 0x1B7B,
    [Description("Kaltech Lighting Systems")]
    Kaltech_Lighting_Systems = 0x1B7E,
    [Description("Vossloh-Schwabe Deutschland GmbH")]
    Vossloh_Schwabe_Deutschland_GmbH = 0x1B9C,
    [Description("Guangzhou Weiyuan Electron Technology Co., Ltd.")]
    Guangzhou_Weiyuan_Electron_Technology_Co_Ltd = 0x1BAB,
    [Description("PH Lightning AB")]
    PH_Lightning_AB = 0x1BB1,
    [Description("Electroniques et Spectacle")]
    Electroniques_et_Spectacle = 0x1BBD,
    [Description("ALS Stanislaw Binkiewicz")]
    ALS_Stanislaw_Binkiewicz = 0x1BC0,
    [Description("Studio S Music City")]
    Studio_S_Music_City = 0x1BC6,
    [Description("Vehtec Tecnologia Ltda")]
    Vehtec_Tecnologia_Ltda = 0x1C80,
    [Description("LTT sp. z o.o.")]
    LTT_sp_z_oo = 0x1CAB,
    [Description("HBZZ (not registered at ESTA)")]
    HBZZ = 0x1DD6,
    [Description("SSE GmbH")]
    SSE_GmbH = 0x1E42,
    [Description("Moda Light")]
    Moda_Light = 0x1E8D,
    [Description("Rekjndäl Systems")]
    Rekjndael_Systems = 0x1E96,
    [Description("Masiero s.r.l.")]
    Masiero_srl = 0x1ECF,
    [Description("Antari Lighting And Effects Ltd.")]
    Antari_Lighting_And_Effects_Ltd = 0x1ED8,
    [Description("Zboxes Intelligent Technology (Shanghai) Co., Ltd.")]
    Zboxes_Intelligent_Technology_Shanghai_Co_Ltd = 0x2009,
    [Description("Vault189 Pty. Ltd.")]
    Vault189_Pty_Ltd = 0x200A,
    [Description("Gantom Lighting & Controls")]
    Gantom_Lighting_and_Controls = 0x2011,
    [Description("Padura Elektronik GmbH")]
    Padura_Elektronik_GmbH = 0x207F,
    [Description("ALADIN Architekturlicht GmbH")]
    ALADIN_Architekturlicht_GmbH = 0x20A6,
    [Description("IlluminaPi SAS")]
    IlluminaPi_SAS = 0x20AB,
    [Description("AZ e-lite Pte Ltd")]
    AZ_e_lite_Pte_Ltd = 0x20AD,
    [Description("Alkalite LED Technology Corp")]
    Alkalite_LED_Technology_Corp = 0x20B6,
    [Description("Electron SA")]
    Electron_SA = 0x20B8,
    [Description("ARRI")]
    ARRI = 0x20B9,
    [Description("AusChristmasLighting")]
    AusChristmasLighting = 0x20BA,
    [Description("Able Laser Tech Co., Ltd.")]
    Able_Laser_Tech_Co_Ltd = 0x20BB,
    [Description("Beijing Pargolite Technology Co., Ltd.")]
    Beijing_Pargolite_Technology_Co_Ltd = 0x20BC,
    [Description("Foshan Yoline Lighting Equipment Co., Ltd.")]
    Foshan_Yoline_Lighting_Equipment_Co_Ltd = 0x20BD,
    [Description("Uranus Lighting Co., Ltd.")]
    Uranus_Lighting_Co_Ltd = 0x20BE,
    [Description("Guangzhou Taifeng Stage Lighting Audio Equipment Factory")]
    Guangzhou_Taifeng_Stage_Lighting_Audio_Equipment_Factory = 0x20BF,
    [Description("KappaStyle Productions.")]
    KappaStyle_Productions = 0x20C0,
    [Description("BrightBeats, LLC")]
    BrightBeats_LLC = 0x20C1,
    [Description("Demilight")]
    Demilight = 0x20C2,
    [Description("PIXILAB Technologies AB")]
    PIXILAB_Technologies_AB = 0x20C3,
    [Description("Brother,Brother & Sons Aps")]
    Brother_Brother_and_Sons_Aps = 0x2121,
    [Description("BEGLEC NV")]
    BEGLEC_NV = 0x2122,
    [Description("Bart van Stiphout Electronics & Software")]
    Bart_van_Stiphout_Electronics_and_Software = 0x2130,
    [Description("Culture Crew bvba")]
    Culture_Crew_bvba = 0x21A1,
    [Description("CHAUVET Lighting")]
    CHAUVET_Lighting = 0x21A4,
    [Description("CaptSystemes")]
    CaptSystemes = 0x21A9,
    [Description("Coolon Pty Ltd")]
    Coolon_Pty_Ltd = 0x21B3,
    [Description("CHROMLECH")]
    CHROMLECH = 0x21B4,
    [Description("ChromaCove LLC")]
    ChromaCove_LLC = 0x21B5,
    [Description("C.I.M.E.S. (Conception Installation Maintenance En Eclairage & Sonorisation)")]
    CIMES_Conception_Installation_Maintenance_En_Eclairage_and_Sonorisation = 0x2208,
    [Description("D-Light Designs, LLC")]
    D_Light_Designs_LLC = 0x2216,
    [Description("D.E.F. Srl")]
    DEF_Srl = 0x2222,
    [Description("DAS Integrator Pte Ltd")]
    DAS_Integrator_Pte_Ltd = 0x2224,
    [Description("Dream Solutions Ltd.")]
    Dream_Solutions_Ltd = 0x2239,
    [Description("EAS SYSTEMS")]
    EAS_SYSTEMS = 0x22A0,
    [Description("Elation Lighting Inc.")]
    Elation_Lighting_Inc = 0x22A6,
    [Description("Engineering Solutions Inc.")]
    Engineering_Solutions_Inc = 0x22A9,
    [Description("EUTRAC - Intelligent Lighting GmbH")]
    EUTRAC_Intelligent_Lighting_GmbH = 0x22AA,
    [Description("EVC")]
    EVC = 0x22AB,
    [Description("Etherlight")]
    Etherlight = 0x22B9,
    [Description("Focon Showtechnic")]
    Focon_Showtechnic = 0x2337,
    [Description("Humanlitech Co., Ltd.")]
    Humanlitech_Co_Ltd = 0x2338,
    [Description("Sky-Skan Europe GmbH")]
    Sky_Skan_Europe_GmbH = 0x2339,
    [Description("4 Frames Lost UG")]
    _4_Frames_Lost_UG = 0x233A,
    [Description("Litecraft (not registered at ESTA)")]
    Litecraft = 0x2353,
    [Description("Oriol Calabuig Alemany")]
    Oriol_Calabuig_Alemany = 0x2394,
    [Description("Gekko Technology Ltd.")]
    Gekko_Technology_Ltd = 0x23B2,
    [Description("ApplyLight Oy")]
    ApplyLight_Oy = 0x2410,
    [Description("HB-Laserkomponenten GmbH")]
    HB_Laserkomponenten_GmbH = 0x2421,
    [Description("Hungaroflash")]
    Hungaroflash = 0x242A,
    [Description("Helvar Ltd")]
    Helvar_Ltd = 0x2432,
    [Description("Hale Microsystems LLC")]
    Hale_Microsystems_LLC = 0x2470,
    [Description("Lighting Innovation Group AG")]
    Lighting_Innovation_Group_AG = 0x24A3,
    [Description("IT Ihme")]
    IT_Ihme = 0x24AA,
    [Description("RATOC Systems, Inc.")]
    RATOC_Systems_Inc = 0x2500,
    [Description("Xero Manufacturing Pty Limited")]
    Xero_Manufacturing_Pty_Limited = 0x2501,
    [Description("LEADER LIGHT s.r.o.")]
    LEADER_LIGHT_sro = 0x2621,
    [Description("LDDE Vertriebs Gmbh")]
    LDDE_Vertriebs_Gmbh = 0x2622,
    [Description("Leonh Hardware Enterprise Inc.")]
    Leonh_Hardware_Enterprise_Inc = 0x2623,
    [Description("Lisys Fenyrendszer Zrt.")]
    Lisys_Fenyrendszer_Zrt = 0x2624,
    [Description("LLT Lichttechnik GmbH&CO.KG")]
    LLT_Lichttechnik_GmbH_and_CO_KG = 0x2626,
    [Description("Guangzhou Megota Technology Co., Ltd.")]
    Guangzhou_Megota_Technology_Co_Ltd = 0x2627,
    [Description("Laservision")]
    Laservision = 0x2630,
    [Description("Lehigh Electric Products")]
    Lehigh_Electric_Products = 0x2632,
    [Description("LjusDesign AB")]
    LjusDesign_AB = 0x2635,
    [Description("Lumonic Limited")]
    Lumonic_Limited = 0x2636,
    [Description("Loxone Electronics GmbH")]
    Loxone_Electronics_GmbH = 0x2637,
    [Description("Lumenec Pty. Ltd.")]
    Lumenec_Pty_Ltd = 0x263A,
    [Description("I-Pix Digital Light Ltd.")]
    I_Pix_Digital_Light_Ltd = 0x263C,
    [Description("MEGATECHNICS Ltd.")]
    MEGATECHNICS_Ltd = 0x26A2,
    [Description("Milford Instruments Ltd.")]
    Milford_Instruments_Ltd = 0x26B4,
    [Description("Nila Inc.")]
    Nila_Inc = 0x2724,
    [Description("Lumikit")]
    Lumikit = 0x2727,
    [Description("Nixer Ltd.")]
    Nixer_Ltd = 0x2734,
    [Description("Callegenix LLC")]
    Callegenix_LLC = 0x27A8,
    [Description("Pioneer Corporation")]
    Pioneer_Corporation = 0x2821,
    [Description("Peter Maes Technology")]
    Peter_Maes_Technology = 0x2826,
    [Description("Peternet Electronics BVBA")]
    Peternet_Electronics_BVBA = 0x2827,
    [Description("PR-Electronic")]
    PR_Electronic = 0x2829,
    [Description("Planungsbuero")]
    Planungsbuero = 0x2836,
    [Description("MTC maintronic GmbH")]
    MTC_maintronic_GmbH = 0x28E1,
    [Description("ROAL Electronics SpA")]
    ROAL_Electronics_SpA = 0x2927,
    [Description("Lifetime Music Academy")]
    Lifetime_Music_Academy = 0x297E,
    [Description("Getlux Ltd.")]
    Getlux_Ltd = 0x2984,
    [Description("ALL-DO INTERNATIONAL CO., LTD.")]
    ALL_DO_INTERNATIONAL_CO_LTD = 0x2999,
    [Description("Sturdy Corporation")]
    Sturdy_Corporation = 0x29A1,
    [Description("SRS Light Design")]
    SRS_Light_Design = 0x29A9,
    [Description("Steinigke Showtechnic GmbH")]
    Steinigke_Showtechnic_GmbH = 0x29AA,
    [Description("Selectron Bvba")]
    Selectron_Bvba = 0x29B2,
    [Description("Showtec (Highlite International B.V.)")]
    Showtec_Highlite_International_BV = 0x29B4,
    [Description("Sundrax, LLC")]
    Sundrax_LLC = 0x29B7,
    [Description("Spotlight s.r.l.")]
    Spotlight_srl = 0x29B8,
    [Description("State Automation Pty Ltd.")]
    State_Automation_Pty_Ltd = 0x29BA,
    [Description("Stroytsirk LLC")]
    Stroytsirk_LLC = 0x29E8,
    [Description("Thorn Lighting Limited")]
    Thorn_Lighting_Limited = 0x2A25,
    [Description("Toni Maroni Gmb")]
    Toni_Maroni_Gmb = 0x2A26,
    [Description("Urban Visuals & Effects Ltd.")]
    Urban_Visuals_and_Effects_Ltd = 0x2AAB,
    [Description("Visual Productions")]
    Visual_Productions = 0x2B28,
    [Description("MaNima Technologies BV")]
    MaNima_Technologies_BV = 0x2B29,
    [Description("WERPAX bvba")]
    WERPAX_bvba = 0x2BA2,
    [Description("The White Rabbit Company, Inc.")]
    The_White_Rabbit_Company_Inc = 0x2BA9,
    [Description("Williams Electronic Design Ltd.")]
    Williams_Electronic_Design_Ltd = 0x2BB4,
    [Description("DMX4ALL GmbH")]
    DMX4ALL_GmbH = 0x2C1A,
    [Description("XTBA")]
    XTBA = 0x2C2A,
    [Description("Lighting Services Inc.")]
    Lighting_Services_Inc = 0x2CE0,
    [Description("Guangzhou Jiuhao Electronic Technology Co., Ltd.")]
    Guangzhou_Jiuhao_Electronic_Technology_Co_Ltd = 0x2DB9,
    [Description("Stellascapes")]
    Stellascapes = 0x2DC8,
    [Description("Waylight")]
    Waylight = 0x2DDD,
    [Description("Luminlite Electronics Co., Ltd.")]
    Luminlite_Electronics_Co_Ltd = 0x2DDE,
    [Description("Carpetlight GmbH")]
    Carpetlight_GmbH = 0x2DDF,
    [Description("PushingPixels")]
    PushingPixels = 0x3000,
    [Description("Elemental LED, Inc.")]
    Elemental_LED_Inc = 0x3001,
    [Description("Siberian Lighting")]
    Siberian_Lighting = 0x3002,
    [Description("ChamSix")]
    ChamSix = 0x3003,
    [Description("de koster Special Effects")]
    de_koster_Special_Effects = 0x3235,
    [Description("DMG Lumiere")]
    DMG_Lumiere = 0x3331,
    [Description("Teclumen s.r.l.")]
    Teclumen_srl = 0x3332,
    [Description("NightStarry Electronics Co., LTD.")]
    NightStarry_Electronics_Co_LTD = 0x3333,
    [Description("Macostar International Ltd.")]
    Macostar_International_Ltd = 0x3388,
    [Description("Global Design Solutions, Ltd.")]
    Global_Design_Solutions = 0x3434,
    [Description("Figure 53, LLC")]
    Figure_53_LLC = 0x3533,
    [Description("Five4, LLC")]
    Five4_LLC = 0x3534,
    [Description("Changsha Spark Technology Electronics Ltd.")]
    Changsha_Spark_Technology_Electronics_Ltd = 0x3535,
    [Description("Cindy Professional Lighting Co., Ltd.")]
    Cindy_Professional_Lighting_Co_Ltd = 0x3536,
    [Description("Novacorp Inc.")]
    Novacorp_Inc = 0x3537,
    [Description("Lightnet sp. z o. o.")]
    Lightnet_sp_z_o_o = 0x3538,
    [Description("Lumishore Ltd. UK")]
    Lumishore_Ltd_UK = 0x361D,
    [Description("Lumenpulse Lighting Inc.")]
    Lumenpulse_Lighting_Inc = 0x3638,
    [Description("Boogy Brothers Showequipment")]
    Boogy_Brothers_Showequipment = 0x37D0,
    [Description("Lichttechnik & Sonderbau")]
    Lichttechnik_and_Sonderbau = 0x37D7,
    [Description("Sehr gute GmbH")]
    Sehr_gute_GmbH = 0x37DD,
    [Description("OndeLight LTD")]
    OndeLight_LTD = 0x3800,
    [Description("SFX Controllers Sweden AB")]
    SFX_Controllers_Sweden_AB = 0x3801,
    [Description("Yifeng Lighting Co., Ltd.")]
    Yifeng_Lighting_Co_Ltd = 0x3805,
    [Description("ACME EFFECTS LTD.")]
    ACME_Effects_Ltd = 0x3806,
    [Description("LanBolight Technology Co., LTD.")]
    LanBolight_Technology_Co_LTD = 0x3868,
    [Description("Fly Dragon Lighting Equipment Co.,ltd")]
    Fly_Dragon_Lighting_Equipment_Co_ltd = 0x3888,
    [Description("Guangzhou Yajiang (Yagang - Silver Star) Photoelectric Equipment Ltd.")]
    Guangzhou_Yajiang_Yagang_Silver_Star_Photoelectric_Equipment_Ltd = 0x388A,
    [Description("TheOlymp - Networking & InterNet Services")]
    TheOlymp_Networking_and_InterNet_Services = 0x3A37,
    [Description("Black Tank Engineering")]
    Black_Tank_Engineering = 0x3AFC,
    [Description("NXP Semiconductors B.V.")]
    NXP_Semiconductors_BV = 0x3B10,
    [Description("Shenzhen Eastar Electronic Co., Ltd.")]
    Shenzhen_Eastar_Electronic_Co_Ltd = 0x3B88,
    [Description("zactrack Lighting Technologies Gmbh")]
    zactrack_Lighting_Technologies_Gmbh = 0x3D30,
    [Description("Quasar Science LLC")]
    Quasar_Science_LLC = 0x400D,
    [Description("SAN JACK ANALOG HOUSE CO., LTD.")]
    SAN_JACK_ANALOG_HOUSE_CO_LTD = 0x4051,
    [Description("Altman Stage Lighting")]
    Altman_Stage_Lighting = 0x4131,
    [Description("AVAB America, Inc.")]
    AVAB_America_Inc = 0x4141,
    [Description("Filmgear, Inc.")]
    Filmgear_Inc = 0x4142,
    [Description("AC Lasers")]
    AC_Lasers = 0x4143,
    [Description("ADB - TTV Technologies nv")]
    ADB_TTV_Technologies_nv = 0x4144,
    [Description("ADE ELETTRONICA srl")]
    ADE_ELETTRONICA_srl = 0x4145,
    [Description("AUS FX")]
    AUS_FX = 0x4146,
    [Description("Anidea Engineering, Inc.")]
    Anidea_Engineering_Inc = 0x4149,
    [Description("Guangzhou Aiminte Technology Co., Ltd.")]
    Guangzhou_Aiminte_Technology_Co_Ltd = 0x414A,
    [Description("Artistic Licence Engineering Ltd.")]
    Artistic_Licence_Engineering_Ltd = 0x414C,
    [Description("Amptown Lichttechnik GmbH")]
    Amptown_Lichttechnik_GmbH = 0x414D,
    [Description("Anytronics Ltd.")]
    Anytronics_Ltd = 0x414E,
    [Description("Apogee Lighting")]
    Apogee_Lighting = 0x4150,
    [Description("Aquarii, Inc.")]
    Aquarii_Inc = 0x4151,
    [Description("Audio Scene")]
    Audio_Scene = 0x4153,
    [Description("Arnold Tang Productions")]
    Arnold_Tang_Productions = 0x4154,
    [Description("Audio Visual Devices P/L")]
    Audio_Visual_Devices_P_L = 0x4156,
    [Description("Adelto Industries Ltd.")]
    Adelto_Industries_Ltd = 0x4164,
    [Description("Alenco BV")]
    Alenco_BV = 0x416C,
    [Description("ARNOLD LICHTTECHNIK")]
    ARNOLD_LICHTTECHNIK = 0x4172,
    [Description("Astera")]
    Astera = 0x4173,
    [Description("AYRTON")]
    AYRTON = 0x4179,
    [Description("BECKHOFF Automation GmbH")]
    BECKHOFF_Automation_GmbH = 0x4241,
    [Description("Bill Coghill Company : Bill Coghill Design")]
    Bill_Coghill_Company_Bill_Coghill_Design = 0x4243,
    [Description("Bytecraft Entertainment Pty Ltd")]
    Bytecraft_Entertainment_Pty_Ltd = 0x4245,
    [Description("BL Lighting")]
    BL_Lighting = 0x424C,
    [Description("BOTEX")]
    BOTEX = 0x424F,
    [Description("Barco")]
    Barco = 0x4253,
    [Description("Birket Engineering, Inc.")]
    Birket_Engineering_Inc = 0x42A2,
    [Description("Design Partners of Canada")]
    Design_Partners_of_Canada = 0x4321,
    [Description("432audio")]
    _432audio = 0x432A,
    [Description("CDCA Ltd.")]
    CDCA_Ltd = 0x4344,
    [Description("CAST Software")]
    CAST_Software = 0x4347,
    [Description("C.I.Tronics Lighting Designers Ltda")]
    CI_Tronics_Lighting_Designers_Ltda = 0x4349,
    [Description("Color Kinetics Inc.")]
    Color_Kinetics_Inc = 0x434B,
    [Description("Crealux GmbH & Co. KG")]
    Crealux_GmbH_and_Co_KG = 0x434C,
    [Description("Coemar Spa")]
    Coemar_Spa = 0x434D,
    [Description("Cortex Design")]
    Cortex_Design = 0x434F,
    [Description("CLAY PAKY S.p.A")]
    CLAY_PAKY_SpA = 0x4350,
    [Description("Capricorn Software")]
    Capricorn_Software = 0x4353,
    [Description("City Theatrical, Inc.")]
    City_Theatrical = 0x4354,
    [Description("Connex GmbH")]
    Connex_GmbH = 0x4358,
    [Description("Cinetix Medien u. Interface GmbH")]
    Cinetix_Medien_u_Interface_GmbH = 0x4369,
    [Description("CODEM MUSIC S.r.l.")]
    CODEM_MUSIC_Srl = 0x436F,
    [Description("DIGITAL ART SYSTEM")]
    DIGITAL_ART_SYSTEM = 0x4441,
    [Description("ELETTROLAB S.r.l.")]
    ELETTROLAB_Srl = 0x4442,
    [Description("Claudio Dal Cero Engineering")]
    Claudio_Dal_Cero_Engineering = 0x4443,
    [Description("D.O.M. Datenverarbeitung GmbH")]
    DOM_Datenverarbeitung_GmbH = 0x4444,
    [Description("Dezelectric Kft.")]
    Dezelectric_Kft = 0x4445,
    [Description("Doug Fleenor Design, Inc.")]
    Doug_Fleenor_Design_Inc = 0x4446,
    [Description("Durand Interstellar, Inc.")]
    Durand_Interstellar_Inc = 0x4449,
    [Description("Dove Lighting Systems, Inc.")]
    Dove_Lighting_Systems_Inc = 0x444C,
    [Description("Digimedia Multimedia Lighting Solutions")]
    Digimedia_Multimedia_Lighting_Solutions = 0x444D,
    [Description("DALCNET SRL")]
    DALCNET_SRL = 0x444E,
    [Description("DMXPROFI.EU GmbH i.G.")]
    DMXPROFI_EU_GmbH_iG = 0x4450,
    [Description("Guangzhou Desheng Lighting Industrial Co., Ltd.")]
    Guangzhou_Desheng_Lighting_Industrial_Co_Ltd = 0x4453,
    [Description("Devantech Ltd.")]
    Devantech_Ltd = 0x4456,
    [Description("DF elettronica s.r.l.")]
    DF_elettronica_srl = 0x4466,
    [Description("Diamante Lighting Srl")]
    Diamante_Lighting_Srl = 0x4469,
    [Description("Guangdong Delos Lighting Industrial Co.,Ltd.")]
    Guangdong_Delos_Lighting_Industrial_Co_Ltd = 0x446C,
    [Description("LEDdynamics, Inc.")]
    LEDdynamics_Inc = 0x4533,
    [Description("E:cue Control GmbH")]
    E_cue_Control_GmbH = 0x453A,
    [Description("Engineering Arts")]
    Engineering_Arts = 0x4541,
    [Description("EC Elettronica Srl")]
    EC_Elettronica_Srl = 0x4543,
    [Description("Electronics Diversified LLC")]
    Electronics_Diversified_LLC = 0x4544,
    [Description("EastSun Technology Co. Ltd.")]
    EastSun_Technology_Co_Ltd = 0x4545,
    [Description("Ingenieurbuero fuer Nachrichtentechnik in der Studio und Veranstaltungstechnik")]
    Ingenieurbuero_fuer_Nachrichtentechnik_in_der_Studio_und_Veranstaltungstechnik = 0x454C,
    [Description("ELM Video Technology, Inc.")]
    ELM_Video_Technology_Inc = 0x454D,
    [Description("ENTTEC Pty Ltd")]
    ENTTEC = 0x454E,
    [Description("EREA")]
    EREA = 0x4552,
    [Description("ERAL srl")]
    ERAL_srl = 0x4553,
    [Description("Entertainment Technology")]
    Entertainment_Technology = 0x4554,
    [Description("Les Eclairages Lou Inc.")]
    Les_Eclairages_Lou_Inc = 0x4563,
    [Description("Element Labs Inc.")]
    Element_Labs_Inc = 0x456C,
    [Description("OKEROAB AB")]
    OKEROAB_AB = 0x4631,
    [Description("Flashlight/Ampco Holding")]
    Flashlight_Ampco_Holding = 0x464C,
    [Description("IT & Eventtechnik Fabian Stumpf")]
    IT_and_Eventtechnik_Fabian_Stumpf = 0x4653,
    [Description("Flexvisual")]
    Flexvisual = 0x4656,
    [Description("The Fountain Workshop Ltd.")]
    The_Fountain_Workshop_Ltd = 0x4657,
    [Description("Magic FX B.V.")]
    Magic_FX_bv = 0x4658,
    [Description("Global Special Effects")]
    Global_Special_Effects = 0x4678,
    [Description("Goddard Design Co.")]
    Goddard_Design_Co = 0x4744,
    [Description("GPE srl")]
    GPE_srl = 0x4745,
    [Description("G&G LED Lighting")]
    G_and_G_LED_Lighting = 0x4747,
    [Description("G-LEC Europe GmbH")]
    G_LEC_Europe_GmbH = 0x474C,
    [Description("DES")]
    DES = 0x4750,
    [Description("Greenlite")]
    Greenlite = 0x4752,
    [Description("Guangzhou Haoyang Electronic Co., Ltd.")]
    Guangzhou_Haoyang_Electronic_Co_Ltd = 0x4753,
    [Description("General Luminaire (Shanghai) Ltd.")]
    General_Luminaire_Shanghai_Ltd = 0x476C,
    [Description("VOD VISUAL.CO. (UK) Ltd.")]
    VOD_VISUAL_CO_UK_Ltd = 0x4800,
    [Description("Capture Visualisation AB")]
    Capture_Visualisation_AB = 0x4801,
    [Description("Horizon Control Inc.")]
    Horizon_Control_Inc = 0x4843,
    [Description("HxDx")]
    HxDx = 0x4844,
    [Description("Howard Eaton Lighting Ltd.")]
    Howard_Eaton_Lighting = 0x4845,
    [Description("HBE Lighting Systems")]
    HBE_Lighting_Systems = 0x484C,
    [Description("Hollywood Controls Inc.")]
    Hollywood_Controls_Inc = 0x484F,
    [Description("Enfis Ltd")]
    Enfis_Ltd = 0x4856,
    [Description("Rena Electronica B.V.")]
    Rena_Electronica_BV = 0x4881,
    [Description("inoage GmbH")]
    inoage_GmbH = 0x4941,
    [Description("IBEX UK Limited")]
    IBEX_UK_Limited = 0x4942,
    [Description("Ingham Designs")]
    Ingham_Designs = 0x4944,
    [Description("Insta Elektro GmbH")]
    Insta_Elektro_GmbH = 0x4945,
    [Description("IGuzzini illuminazione spa")]
    IGuzzini_illuminazione_spa = 0x4947,
    [Description("Ice House Productions")]
    Ice_House_Productions = 0x4948,
    [Description("I-Lum")]
    I_Lum = 0x494C,
    [Description("Interactive Technologies, Inc.")]
    Interactive_Technologies_Inc = 0x494E,
    [Description("Interesting Products, Inc.")]
    Interesting_Products_Inc = 0x4950,
    [Description("IQAir AG")]
    IQAir_AG = 0x4951,
    [Description("Invisible Rival Incorporated")]
    Invisible_Rival_Incorporated = 0x4952,
    [Description("Integrated System Technologies Ltd.")]
    Integrated_System_Technologies_Ltd = 0x4953,
    [Description("Integrated Theatre, Inc.")]
    Integrated_Theatre_Inc = 0x4954,
    [Description("Innovation Solutions Ltd.")]
    Innovation_Solutions_Ltd = 0x4973,
    [Description("Joshua 1 Systems Inc.")]
    Joshua_1_Systems_Inc = 0x4A31,
    [Description("JANUS srl")]
    JANUS_srl = 0x4A41,
    [Description("JB-lighting GmbH")]
    JB_lighting_GmbH = 0x4A42,
    [Description("JCNet Co.,Ltd.")]
    JCNet_Co_Ltd = 0x4A43,
    [Description("James Harris")]
    James_Harris = 0x4A48,
    [Description("Johnsson Lighting Technologies AB")]
    Johnsson_Lighting_Technologies_AB = 0x4A4C,
    [Description("JSC 'MFG'")]
    JSC_MFG = 0x4A53,
    [Description("James Thomas Engineering")]
    James_Thomas_Engineering = 0x4A54,
    [Description("Jands Pty Ltd.")]
    Jands = 0x4A61,
    [Description("RVL techniek")]
    RVL_techniek = 0x4ACC,
    [Description("Gabor Galyas Lighting")]
    Gabor_Galyas_Lighting = 0x4B00,
    [Description("KissBox")]
    KissBox = 0x4B42,
    [Description("TmTech Electronic Co.,Ltd.")]
    TmTech_Electronic_Co_Ltd = 0x4B43,
    [Description("Kino Flo, Inc.")]
    Kino_Flo_Inc = 0x4B46,
    [Description("KLH Electronics PLC")]
    KLH_Electronics_PLC = 0x4B4C,
    [Description("KMX Inc.")]
    KMX_Inc = 0x4B4D,
    [Description("Kevin Redon")]
    Kevin_Redon = 0x4B52,
    [Description("kuwatec, Inc.")]
    kuwatec_Inc = 0x4B55,
    [Description("LAM32 srl")]
    LAM32_srl = 0x4C20,
    [Description("LaserAnimation Sollinger GmbH")]
    LaserAnimation_Sollinger_GmbH = 0x4C41,
    [Description("LC Formation")]
    LC_Formation = 0x4C43,
    [Description("LVDIAN PHOTOELECTRIC SCIENCE TECHNOLOGY LIMITED")]
    LVDIAN_PHOTOELECTRIC_SCIENCE_TECHNOLOGY_LIMITED = 0x4C44,
    [Description("Leviton Manufacturing Co., Inc.")]
    Leviton_Manufacturing_Co_Inc = 0x4C45,
    [Description("LightGeist Ltd.")]
    LightGeist_Ltd = 0x4C47,
    [Description("Luminex")]
    LUMINEX_Lighting_Control_Equipment_bvba = 0x4C4C,
    [Description("Ultratec Special Effects")]
    Ultratec_Special_Effects = 0x4C4D,
    [Description("LightProcessor Ltd")]
    LightProcessor_Ltd = 0x4C50,
    [Description("High End Systems Inc.")]
    High_End_Systems_Inc = 0x4C52,
    [Description("Licht-, Steuer- und Schaltanlagenbau GmbH (LSS GmbH)")]
    Licht_Steuer_und_Schaltanlagenbau_GmbH_LSS_GmbH = 0x4C53,
    [Description("Licht-Technik")]
    Licht_Technik = 0x4C54,
    [Description("LumenRadio AB")]
    LumenRadio_AB = 0x4C55,
    [Description("LEDValley Technologies Sdn Bhd")]
    LEDValley_Technologies_Sdn_Bhd = 0x4C56,
    [Description("LightWild LC")]
    LightWild_LC = 0x4C57,
    [Description("Lex Products Corp.")]
    Lex_Products_Corp = 0x4C58,
    [Description("Laser Technology Ltd.")]
    Laser_Technology_Ltd = 0x4C59,
    [Description("LightMinded Industries, Inc. / Sumolight GmbH")]
    LightMinded_Industries_Inc = 0x4C5A,
    [Description("LightLife, Gesellschaft fur audiovisuelle Erlebnisse mbH")]
    LightLife_Gesellschaft_fur_audiovisuelle_Erlebnisse_mbH = 0x4C5B,
    [Description("LED Team")]
    LED_Team = 0x4C64,
    [Description("Legargeant and Associates")]
    Legargeant_and_Associates = 0x4C65,
    [Description("LIGHTOLIER")]
    LIGHTOLIER = 0x4C69,
    [Description("Lampo Lighting Designers")]
    Lampo_Lighting_Designers = 0x4C6C,
    [Description("LSC Control Systems Pty Ltd")]
    LSC = 0x4C73,
    [Description("acdc LED Ltd.")]
    acdc_LED_Ltd = 0x4CDC,
    [Description("LED Company s.r.o.")]
    LED_Company_sro = 0x4CE5,
    [Description("MA Lighting Technology GmbH")]
    MA_Lighting_Technology_GmbH = 0x4D41,
    [Description("LAN Systems--Midibox project")]
    LAN_Systems_Midibox_project = 0x4D42,
    [Description("MDG")]
    MDG = 0x4D44,
    [Description("Mode Lighting (UK) Ltd.")]
    Mode_Lighting_UK_Ltd = 0x4D4C,
    [Description("Martin Professional A/S")]
    Martin_Professional_AS = 0x4D50,
    [Description("medien technik cords")]
    medien_technik_cords = 0x4D54,
    [Description("Avolites Ltd.")]
    Avolites_Ltd = 0x4D56,
    [Description("MX design")]
    MX_design = 0x4D58,
    [Description("Covert Science GmbH")]
    Covert_Science_GmbH = 0x4D5A,
    [Description("MARTINI S.p.A.")]
    MARTINI_SpA = 0x4D61,
    [Description("Mueller Elektronik")]
    Mueller_Elektronik = 0x4D77,
    [Description("Company NA")]
    Company_NA = 0x4E41,
    [Description("NJD Electronics")]
    NJD_Electronics = 0x4E4A,
    [Description("NOVALIGHT S.r.l.")]
    NOVALIGHT_Srl = 0x4E4C,
    [Description("AIM Northwest")]
    AIM_Northwest = 0x4E57,
    [Description("Niko")]
    Niko = 0x4E69,
    [Description("Oase GmbH")]
    Oase_GmbH = 0x4F41,
    [Description("Offstage Controls (formerly Obsidian Control)")]
    Offstage_Controls = 0x4F43,
    [Description("DDS Elettronica")]
    DDS_Elettronica = 0x4F4C,
    [Description("Outsight Pty Ltd.")]
    Outsight_Pty_Ltd = 0x4F75,
    [Description("http://www.orangepi-dmx.org")]
    http_www_orangepi_dmx_org = 0x5000,
    [Description("Hua Yuan Ke Tai")]
    Hua_Yuan_Ke_Tai = 0x5001,
    [Description("Shanghai Shylon Optoelectronic Technology Co., Ltd.")]
    Shanghai_Shylon_Optoelectronic_Technology_Co_Ltd = 0x5002,
    [Description("Futlight Optoelectronics Co.,Ltd.")]
    Futlight_Optoelectronics_Co_Ltd = 0x5003,
    [Description("Shanghai Sansi Electronic Engineering Co.,Ltd")]
    Shanghai_Sansi_Electronic_Engineering_Co_Ltd = 0x5004,
    [Description("MEDIAM Ltd. (Modus brand)")]
    MEDIAM_Ltd_Modus_brand = 0x5005,
    [Description("Alfalite")]
    Alfalite = 0x5007,
    [Description("Chengdu Chengyu Electronic Technology Co., Ltd.")]
    Chengdu_Chengyu_Electronic_Technology_Co_Ltd = 0x5008,
    [Description("Izzro Optoelectronics Technology Co., Ltd.")]
    Izzro_Optoelectronics_Technology_Co_Ltd = 0x5009,
    [Description("AU Optronics Corporation (AUO)")]
    AU_Optronics_Corporation_AUO = 0x500A,
    [Description("WebKat Eletronic's")]
    WebKat_Eletronics = 0x500B,
    [Description("L.E.C. Societe Lyonnaise D' Equipement Et De Controle")]
    LEC_Societe_Lyonnaise_D_Equipement_Et_De_Controle = 0x500C,
    [Description("Shenzhen Viye Technology Co., Ltd.")]
    Shenzhen_Viye_Technology_Co_Ltd = 0x5010,
    [Description("Guangzhou Skydance Co., Ltd.")]
    Guangzhou_Skydance_Co_Ltd = 0x5011,
    [Description("American Lighting")]
    American_Lighting = 0x5017,
    [Description("Guangzhou Color Imagination LED Lighting Ltd.")]
    Guangzhou_Color_Imagination_LED_Lighting_Ltd = 0x5040,
    [Description("Philips Entertainment Lighting Asia")]
    Philips_Entertainment_Lighting_Asia = 0x5041,
    [Description("Pathway Connectivity Inc.")]
    Pathway_Connectivity_Inc = 0x5043,
    [Description("Peperoni Lighting-Solutions")]
    Peperoni_Lighting_Solutions = 0x504C,
    [Description("Peter Meyer Project Management Adviser GmbH")]
    Peter_Meyer_Project_Management_Adviser_GmbH = 0x504D,
    [Description("Uni-Bright nv")]
    Uni_Bright_nv = 0x504E,
    [Description("Newton Engineering and Design Group LLC")]
    Newton_Engineering_and_Design_Group_LLC = 0x5050,
    [Description("PDQ Manufacturing, Inc")]
    PDQ_Manufacturing_Inc = 0x5051,
    [Description("Production Resource Group")]
    Production_Resource_Group = 0x5052,
    [Description("Philips Selecon")]
    Philips_Selecon = 0x5053,
    [Description("PXM s.c.")]
    PXM_sc = 0x5058,
    [Description("LED, Inc.")]
    LED_Inc = 0x5062,
    [Description("Peradise")]
    Peradise = 0x5065,
    [Description("Pfannenberg GmbH")]
    Pfannenberg_GmbH = 0x5066,
    [Description("Philips Lighting BV")]
    Philips_Lighting_BV = 0x5068,
    [Description("Show Light Oy")]
    Show_Light_Oy = 0x5070,
    [Description("Raindrop-Media")]
    Raindrop_Media = 0x5071,
    [Description("ARRI Rental Deutschland GmbH")]
    ARRI_Rental_Deutschland_GmbH = 0x5072,
    [Description("Pulsar Light of Cambridge Ltd.")]
    Pulsar_Light_of_Cambridge_Ltd = 0x5075,
    [Description("Altec Di Gregorio Andrea")]
    Altec_Di_Gregorio_Andrea = 0x5099,
    [Description("Luxibel")]
    Luxibel = 0x5100,
    [Description("LBT Electronics Pvt. Ltd.")]
    LBT_Electronics_Pvt_Ltd = 0x5101,
    [Description("INDATA d.o.o.")]
    INDATA_doo = 0x5102,
    [Description("DJPOWER ELECTRONIC STAGE LIGHTING FIXTURE FACTORY (GUANGZHOU)")]
    DJPOWER_ELECTRONIC_STAGE_LIGHTING_FIXTURE_FACTORY_GUANGZHOU = 0x512D,
    [Description("JAP Optoelectronic Ltd.")]
    JAP_Optoelectronic_Ltd = 0x5149,
    [Description("QMAXZ lighting")]
    QMAXZ_lighting = 0x514D,
    [Description("QuickSilver Controls, Inc.")]
    QuickSilver_Controls_Inc = 0x5153,
    [Description("Shenzhen Sunricher Technology Co.,Ltd.")]
    Shenzhen_Sunricher_Technology_Co_Ltd = 0x5168,
    [Description("Quicklights")]
    Quicklights = 0x516C,
    [Description("Innovative Dimmers LLC (Ratpac dimmers)")]
    Innovative_Dimmers_LLC_Ratpac_dimmers = 0x51D7,
    [Description("Amperor Electronics (Shenzhen) Co., Ltd.")]
    Amperor_Electronics_Shenzhen_Co_Ltd = 0x51D8,
    [Description("Shenzhen Aotian Technology Co. , Ltd.")]
    Shenzhen_Aotian_Technology_Co_Ltd = 0x5200,
    [Description("Crestron Electronics, Inc.")]
    Crestron_Electronics_Inc = 0x5201,
    [Description("Shenzhen Lianjin Photoelectricity Co., Ltd.")]
    Shenzhen_Lianjin_Photoelectricity_Co_Ltd = 0x5202,
    [Description("Revolution Display")]
    Revolution_Display = 0x5244,
    [Description("Radical Lighting Ltd.")]
    Radical_Lighting_Ltd = 0x524C,
    [Description("RUIZ TECH")]
    RUIZ_TECH = 0x524D,
    [Description("RNC Systems Inc.")]
    RNC_Systems_Inc = 0x524E,
    [Description("RootPath Ltd.")]
    RootPath_Ltd = 0x5250,
    [Description("RoscoLab Ltd.")]
    RoscoLab_Ltd = 0x5252,
    [Description("Robe Show Lighting s.r.o.")]
    Robe_Show_Lighting_sro = 0x5253,
    [Description("Stage Technologies Limited")]
    Stage_Technologies_Limited = 0x5341,
    [Description("Industrias Sola Basic S.A. de C.V.")]
    Industrias_Sola_Basic_SA_de_CV = 0x5342,
    [Description("Ocean Thin Films Inc.")]
    Ocean_Thin_Films_Inc = 0x5343,
    [Description("Stardraw.com Ltd.")]
    Stardraw_com_Ltd = 0x5344,
    [Description("Selador")]
    Selador = 0x5345,
    [Description("Synthe FX, LLC")]
    Synthe_FX_LLC = 0x5346,
    [Description("SGM Technology For Lighting SPA")]
    SGM_Technology_For_Lighting_SPA = 0x5347,
    [Description("Schreder")]
    Schreder = 0x5348,
    [Description("Soundsculpture Incorporated")]
    Soundsculpture_Incorporated = 0x5349,
    [Description("SAS Productions")]
    SAS_Productions = 0x534A,
    [Description("SK-Software")]
    SK_Software = 0x534B,
    [Description("SOUNDLIGHT")]
    SOUNDLIGHT = 0x534C,
    [Description("Sand Network Systems")]
    Sand_Network_Systems = 0x534E,
    [Description("Sean Sill")]
    Sean_Sill = 0x5353,
    [Description("Stagetronics Ltda")]
    Stagetronics_Ltda = 0x5354,
    [Description("Lochmun Ltd.")]
    Lochmun_Ltd = 0x5355,
    [Description("OOO SAMLIGHT")]
    OOO_SAMLIGHT = 0x5356,
    [Description("SpaceCannon vH")]
    SpaceCannon_vH = 0x5363,
    [Description("ShowCAD Control Systems Ltd.")]
    ShowCAD_Control_Systems_Ltd = 0x5368,
    [Description("StageLine Electronic")]
    StageLine_Electronic = 0x536C,
    [Description("Chroma-Q")]
    Chroma_Q = 0x5370,
    [Description("STG-Beikirch Industrieelektronik + Sicherheitstechnik GmbH & Co. KG")]
    STG_Beikirch_Industrieelektronik_plus_Sicherheitstechnik_GmbH_and_Co_KG = 0x5374,
    [Description("SV-wtu eU")]
    SV_wtu_eU = 0x5376,
    [Description("Swisson AG")]
    Swisson_AG = 0x5377,
    [Description("Singularity (UK) Ltd.")]
    Singularity_UK_Ltd = 0x5379,
    [Description("Simon Tech")]
    Simon_Tech = 0x53A8,
    [Description("AUTOLUX Handels- und ProduktionsgmbH")]
    AUTOLUX_Handels_und_ProduktionsgmbH = 0x5431,
    [Description("TecArt Lighting")]
    TecArt_Lighting = 0x5441,
    [Description("Technographic Displays Ltd.")]
    Technographic_Displays_Ltd = 0x5444,
    [Description("TESI Elettronica srl")]
    TESI_Elettronica_srl = 0x5445,
    [Description("Tempest Lighting Inc.")]
    Tempest_Lighting_Inc = 0x544C,
    [Description("TalentStorm Enterprises, Inc.")]
    TalentStorm_Enterprises_Inc = 0x5453,
    [Description("TamaTech Labo Company Ltd,")]
    TamaTech_Labo_Company_Ltd = 0x5454,
    [Description("TDE-Lighttech B.V.")]
    TDE_Lighttech_BV = 0x5459,
    [Description("UP-LUX Eletronica Ltda.")]
    UP_LUX_Eletronica_Ltda = 0x5550,
    [Description("StageLAB Projectors and Professional Lighting Ltd.")]
    StageLAB_Projectors_and_Professional_Lighting_Ltd = 0x5553,
    [Description("Martin Sukale Medientechnik GbR")]
    Martin_Sukale_Medientechnik_GbR = 0x5555,
    [Description("Emilum GmbH")]
    Emilum_GmbH = 0x55AA,
    [Description("Vari-Lite")]
    Vari_Lite = 0x564C,
    [Description("Vision Quest Lighting Inc.")]
    Vision_Quest_Lighting_Inc = 0x5651,
    [Description("Megapixel Visual Reality")]
    Megapixel_Visual_Reality = 0x5652,
    [Description("Viso Systems Aps")]
    Viso_Systems_Aps = 0x5653,
    [Description("Shenzhen CAS VU Technologies Co., Ltd.")]
    Shenzhen_CAS_VU_Technologies_Co_Ltd = 0x5655,
    [Description("W-DEV")]
    W_DEV = 0x5744,
    [Description("Wildfire, Inc.")]
    Wildfire_Inc = 0x5746,
    [Description("Wenger / JR Clancy")]
    Wenger_JR_Clancy = 0x5747,
    [Description("Wireless Solution Sweden AB")]
    Wireless_Solution_Sweden_AB = 0x5753,
    [Description("LIGHTMAN (Interlite AB)")]
    LIGHTMAN_Interlite_AB = 0x5754,
    [Description("Wybron, Inc.")]
    Wybron_Inc = 0x5759,
    [Description("X-Laser")]
    X_Laser = 0x584C,
    [Description("Xtraordinary Musical Accolade Systems")]
    Xtraordinary_Musical_Accolade_Systems = 0x584D,
    [Description("Illuminance Technologies")]
    Illuminance_Technologies = 0x5858,
    [Description("XENON ARCHITECTURAL LIGHTING")]
    XENON_ARCHITECTURAL_LIGHTING = 0x5865,
    [Description("Eurolumen (Shanghai) Lighting Co., LTD")]
    Eurolumen_Shanghai_Lighting_Co_LTD = 0x586C,
    [Description("www.doityourselfchristmas.com hobbyists")]
    www_doityourselfchristmas_com_hobbyists = 0x586D,
    [Description("Plsao Optoelectronics Technology Co., Ltd.")]
    Plsao_Optoelectronics_Technology_Co_Ltd = 0x5888,
    [Description("GUANGZHOU YUEPENG ELECTRONIC TECHNOLOGY CO., LTD.")]
    GUANGZHOU_YUEPENG_ELECTRONIC_TECHNOLOGY_CO_LTD = 0x594B,
    [Description("Zingerli Show Engineering")]
    Zingerli_Show_Engineering = 0x5A53,
    [Description("OXO")]
    OXO = 0x5C40,
    [Description("L1 Inc.")]
    L1_Inc = 0x5D00,
    [Description("MTS Medientechnik GmbH")]
    MTS_Medientechnik_GmbH = 0x5D01,
    [Description("Underwater Lights Limited")]
    Underwater_Lights_Limited = 0x5D02,
    [Description("Mediatec Group")]
    Mediatec_Group = 0x5DAC,
    [Description("Multisenses GmbH")]
    Multisenses_GmbH = 0x5E5D,
    [Description("Converging Systems Inc.")]
    Converging_Systems_Inc = 0x5E5E,
    [Description("Artifice Industries Ltd.")]
    Artifice_Industries_Ltd = 0x6019,
    [Description("Krobox Sdn Bhd")]
    Krobox_Sdn_Bhd = 0x6100,
    [Description("Visenge Pty. Ltd")]
    Visenge_Pty_Ltd = 0x610A,
    [Description("CMYLight (S) Pte. Ltd.")]
    CMYLight_S_Pte_Ltd = 0x6123,
    [Description("Fiilex")]
    Fiilex = 0x6124,
    [Description("Alektra AB")]
    Alektra_AB = 0x614C,
    [Description("Advatek Lighting")]
    Advatek_Lighting = 0x6154,
    [Description("AVID Labs")]
    AVID_Labs = 0x6164,
    [Description("Advanced Lighting Systems")]
    Advanced_Lighting_Systems = 0x616C,
    [Description("LUCITAG Ltd.")]
    LUCITAG_Ltd = 0x6200,
    [Description("NuDelta Digital, LLC")]
    NuDelta_Digital_LLC = 0x6201,
    [Description("ESCO Sp. z o.o.")]
    ESCO_Sp_z_oo = 0x6202,
    [Description("Flektor")]
    Flektor = 0x6203,
    [Description("Shenzhen Absen Optoelectronic Co., Ltd")]
    Shenzhen_Absen_Optoelectronic_Co_Ltd = 0x6204,
    [Description("Zhuhai Ltech Technology Co., Ltd.")]
    Zhuhai_Ltech_Technology_Co_Ltd = 0x6205,
    [Description("Lighting Innovation Company, LLC")]
    Lighting_Innovation_Company_LLC = 0x6206,
    [Description("B&S Elektronische Geräte GmbH")]
    B_and_S_Elektronische_Geraete_GmbH = 0x6273,
    [Description("Mega Systems Inc.")]
    Mega_Systems_Inc = 0x6342,
    [Description("CDS advanced technology bv")]
    CDS_advanced_technology_bv = 0x6364,
    [Description("Cambridge Micro Engineering Limited")]
    Cambridge_Micro_Engineering_Limited = 0x636D,
    [Description("Heliospectra AB")]
    Heliospectra_AB = 0x641A,
    [Description("bdL KG")]
    bdL_KG = 0x644C,
    [Description("Digilin Australia")]
    Digilin_Australia = 0x6461,
    [Description("Dangeross Design")]
    Dangeross_Design = 0x6464,
    [Description("dilitronics GmbH")]
    dilitronics_GmbH = 0x646C,
    [Description("eldoLED BV")]
    eldoLED_BV = 0x646F,
    [Description("Ingenieurburo Steffens")]
    Ingenieurburo_Steffens = 0x6472,
    [Description("Finelite, Inc.")]
    Finelite_Inc = 0x64B9,
    [Description("eBrain GmbH")]
    eBrain_GmbH = 0x6542,
    [Description("LES-TV Ltd.")]
    LES_TV_Ltd = 0x6543,
    [Description("euroGenie")]
    euroGenie = 0x6547,
    [Description("EtherShow")]
    EtherShow = 0x6553,
    [Description("Shantea Controls")]
    Shantea_Controls = 0x6555,
    [Description("Stratus Systems LLC")]
    Stratus_Systems_LLC = 0x6565,
    [Description("ELC lighting")]
    ELC_lighting = 0x656C,
    [Description("Environmental Lighting Solutions")]
    Environmental_Lighting_Solutions = 0x6573,
    [Description("Electronic Theatre Controls Inc.")]
    Electronic_Theatre_Controls_Inc = 0x6574,
    [Description("eventa Aktiengesellschaft")]
    eventa_Aktiengesellschaft = 0x6576,
    [Description("WANTS Electronics Co. Ltd.")]
    WANTS_Electronics_Co_Ltd = 0x6600,
    [Description("Sunlab Technologies S.L.")]
    Sunlab_Technologies_SL = 0x6644,
    [Description("MAD-Effects")]
    MAD_Effects = 0x666D,
    [Description("Freescale Semiconductor U.K. Ltd.")]
    Freescale_Semiconductor_UK_Ltd = 0x6673,
    [Description("Lumisia Co., Ltd.")]
    Lumisia_Co_Ltd = 0x6756,
    [Description("GLP German Light Products GmbH")]
    GLP_German_Light_Products_GmbH = 0x676C,
    [Description("Toshiba Lighting & Technology Corporation")]
    Toshiba_Lighting_and_Technology_Corporation = 0x67F0,
    [Description("ChamberPlus Co., Ltd")]
    ChamberPlus_Co_Ltd = 0x6816,
    [Description("James Embedded Systems Engineering (JESE Ltd)")]
    James_Embedded_Systems_Engineering_JESE_Ltd = 0x6864,
    [Description("Hubbell Entertainment, Inc.")]
    Hubbell_Entertainment_Inc = 0x6865,
    [Description("HERA LED")]
    HERA_LED = 0x686C,
    [Description("iLight Technologies Inc")]
    iLight_Technologies_Inc = 0x694C,
    [Description("Better Way Lighting")]
    Better_Way_Lighting = 0x6969,
    [Description("Immersion Room Inc.")]
    Immersion_Room_Inc = 0x6972,
    [Description("Ittermann electronic GmbH")]
    Ittermann_electronic_GmbH = 0x6974,
    [Description("Roxx")]
    Roxx = 0x6A6A,
    [Description("JPK Systems Limited")]
    JPK_Systems_Limited = 0x6A6B,
    [Description("RAZZ BV")]
    RAZZ_BV = 0x6AC0,
    [Description("Key Delfin")]
    Key_Delfin = 0x6B64,
    [Description("Magical Fountain SA de CV (Magic Fountain)")]
    Magical_Fountain_SA_de_CV_Magic_Fountain = 0x6B69,
    [Description("Remoticom BV")]
    Remoticom_BV = 0x6BEA,
    [Description("Planar Systems, Inc.")]
    Planar_Systems_Inc = 0x6BED,
    [Description("Ephesus Lighting")]
    Ephesus_Lighting = 0x6BEE,
    [Description("Shenzhen Ifountain Technology Ltd.")]
    Shenzhen_Ifountain_Technology_Ltd = 0x6BEF,
    [Description("Lumosa Lighting B.V.")]
    Lumosa_Lighting_BV = 0x6C6C,
    [Description("Zumtobel Lighting GmbH")]
    Zumtobel_Lighting_GmbH = 0x6C6D,
    [Description("Claude Heintz Design")]
    Claude_Heintz_Design = 0x6C78,
    [Description("Ambra Elettronica s.r.l.")]
    Ambra_Elettronica_srl = 0x6C92,
    [Description("MAL Effekt-Technik GmbH")]
    MAL_Effekt_Technik_GmbH = 0x6D61,
    [Description("MBN GmbH")]
    MBN_GmbH = 0x6D62,
    [Description("Sein & Schein GmbH")]
    Sein_and_Schein_GmbH = 0x6D63,
    [Description("LEDeco solution, s.r.o.")]
    LEDeco_solution_sro = 0x6E00,
    [Description("Guangzhou Huaying Stage Lighting Equipment Co. Ltd.")]
    Guangzhou_Huaying_Stage_Lighting_Equipment_Co_Ltd = 0x6F00,
    [Description("DAVAI!JPL")]
    DAVAI_JPL = 0x6F01,
    [Description("hazebase (Uta Raabe e.K.)")]
    hazebase_Uta_Raabe_eK = 0x6F02,
    [Description("Lumina Visual Productions")]
    Lumina_Visual_Productions = 0x6FEA,
    [Description("Insight Lighting")]
    Insight_Lighting = 0x6FEB,
    [Description("Arc Lighting Co. Ltd.")]
    Arc_Lighting_Co_Ltd = 0x6FEC,
    [Description("Explorentis (Lucenti)")]
    Explorentis = 0x6FED,
    [Description("fos design sp. z o.o.")]
    fos_design_sp_z_oo = 0x6FEE,
    [Description("Nippon Ceramic Co., Ltd.")]
    Nippon_Ceramic_Co_Ltd = 0x7000,
    [Description("Guangzhou Leemc Lighting Tech., Co., Ltd.")]
    Guangzhou_Leemc_Lighting_Tech_Co_Ltd = 0x700A,
    [Description("Vice Lighting DWC LLC")]
    Vice_Lighting_DWC_LLC = 0x700B,
    [Description("Guangzhou Titu Technology Co.,Ltd")]
    Guangzhou_Titu_Technology_Co_Ltd = 0x7050,
    [Description("Pharos Architectural Controls")]
    Pharos_Architectural_Controls = 0x7068,
    [Description("SBT GmbH")]
    SBT_GmbH = 0x7070,
    [Description("Pr-Lighting Ltd.")]
    Pr_Lighting_Ltd = 0x7072,
    [Description("PixelRange Inc.")]
    PixelRange_Inc = 0x7078,
    [Description("Pangolin Laser Systems, Inc.")]
    Pangolin_Laser_Systems_Inc = 0x70F0,
    [Description("The Light Source, Inc.")]
    The_Light_Source_Inc = 0x7151,
    [Description("Sean Christopher FX")]
    Sean_Christopher_FX = 0x7363,
    [Description("Ballantyne Strong Inc.")]
    Ballantyne_Strong_Inc = 0x7365,
    [Description("Strand Lighting Ltd.")]
    Strand_Lighting_Ltd = 0x736C,
    [Description("Danalux")]
    Danalux = 0x7400,
    [Description("Harvatek Corporation")]
    Harvatek_Corporation = 0x7401,
    [Description("Chris Kallas")]
    Chris_Kallas = 0x7402,
    [Description("Yenrich Technology Corporation")]
    Yenrich_Technology_Corporation = 0x7403,
    [Description("JG Technical Services")]
    JG_Technical_Services = 0x7471,
    [Description("WET")]
    WET = 0x7764,
    [Description("MKT engineering GmbH & Co. KG")]
    MKT_engineering_GmbH_and_Co_KG = 0x7765,
    [Description("MD teknoloji")]
    MD_teknoloji = 0x7768,
    [Description("DVT Light")]
    DVT_Light = 0x7777,
    [Description("DigitaLicht AG")]
    DigitaLicht_AG = 0x7788,
    [Description("Mole-Richardson Co.")]
    Mole_Richardson_Co = 0x780E,
    [Description("Audiolux Devices LLC")]
    Audiolux_Devices_LLC = 0x783A,
    [Description("XLN-t bvba")]
    XLN_t_bvba = 0x786C,
    [Description("Tontron Photoelectric Co., Limited")]
    Tontron_Photoelectric_Co_Limited = 0x7888,
    [Description("LED Flex Limited")]
    LED_Flex_Limited = 0x78B4,
    [Description("Leprecon / CAE, Inc.")]
    Leprecon_CAE_Inc = 0x7900,
    [Description("Guangzhou Shengyuan Electronic Technology Co., Ltd")]
    Guangzhou_Shengyuan_Electronic_Technology_Co_Ltd = 0x790D,
    [Description("DC Reactive")]
    DC_Reactive = 0x79BC,
    [Description("WEAREONE.world BV")]
    WEAREONE_world_BV = 0x7A1E,
    [Description("Open Lighting")]
    Open_Lighting = 0x7A70,
    [Description("Anaren Inc.")]
    Anaren_Inc = 0x7AA0,
    [Description("WEAD (Wagner Electronic and Design)")]
    WEAD_Wagner_Electronic_and_Design = 0x7AAA,
    [Description("Hyundai Fomex Co., Ltd.")]
    Hyundai_Fomex_Co_Ltd = 0x7AAB,
    [Description("DimLight Ltd.")]
    DimLight_Ltd = 0x7B1B,
    [Description("expanseElectronics")]
    expanseElectronics = 0x7D00,
    [Description("HMB|TEC GmbH")]
    HMB_TEC_GmbH = 0x7D61,
    [Description("Guangzhou ILightings Equipment Co., Ltd.")]
    Guangzhou_ILightings_Equipment_Co_Ltd = 0x7DE7,
    [Description("Shenzhen LAMP Technology Co., Ltd.")]
    Shenzhen_LAMP_Technology_Co_Ltd = 0x7DE8,
    [Description("RobLight A/S")]
    RobLight_AS = 0x7DEA,
    [Description("Krypton")]
    Krypton = 0x7DEB,
    [Description("zencontrol Pty Ltd")]
    zencontrol_Pty_Ltd = 0x7DEE,
    [Description("ADPower Technology (WuXI) Inc.")]
    ADPower_Technology_WuXI_Inc = 0x7EE6,
    [Description("Arthur Digital Solutions Kft")]
    Arthur_Digital_Solutions_Kft = 0x7EE7,
    [Description("Guangzhou Yingfeng Lighting Equipment Co., Ltd.")]
    Guangzhou_Yingfeng_Lighting_Equipment_Co_Ltd = 0x7EE8,
    [Description("Technology Kitchen")]
    Technology_Kitchen = 0x7EE9,
    [Description("Cartwright Engineering")]
    Cartwright_Engineering = 0x7EEA,
    [Description("mylaserpage")]
    mylaserpage = 0x7EEB,
    [Description("SHENZHEN LP Display")]
    SHENZHEN_LP_Display = 0x7EEC,
    [Description("Look Solutions GmbH & Co. KG")]
    Look_Solutions_GmbH_and_Co_KG = 0x7EED,
    [Description("General Lighting Electronic Co., Ltd.")]
    General_Lighting_Electronic_Co_Ltd = 0x7EEE,
    [Description("Huizhou Mounteck Technology Co., Ltd.")]
    Huizhou_Mounteck_Technology_Co_Ltd = 0x7EEF,
    [Description("Zavod promyshlennoi mehanizacyi LTD Co")]
    Zavod_promyshlennoi_mehanizacyi_LTD_Co = 0x7EF0,
}
