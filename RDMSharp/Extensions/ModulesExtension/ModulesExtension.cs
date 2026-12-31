using RDMSharp.RDM.Device.Module;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RDMSharp.Extensions.ModulesExtension;

public sealed class ModulesExtension : AbstractModulesExtension
{
    private static readonly string _key = "BasicModulesExtension";
    private const EManufacturer _manufacturer = EManufacturer.ESTA;
    public sealed override string Key => _key;
    public sealed override EManufacturer Manufacturer => _manufacturer;

    public sealed override bool TryGetModules(ERDM_Parameter[] parameters, ushort deviceModelId, uint softwareVersionId, out IReadOnlyCollection<Type> modules)
    {
        var _modules = new List<Type>();

        // one module per group of parameters the device supports, sorted by the lowest PID of the group;
        // each comment gives the PIDs, the standard of the module and what it is for

        // 0x0010 PROXIED_DEVICES (E1.20-2010)
        // the devices a proxy answers for
        if (parameters.Contains(ERDM_Parameter.PROXIED_DEVICES))
            _modules.Add(typeof(ProxiedDevicesModule));

        // 0x0015 COMMS_STATUS (E1.20-2010)
        // counts of damaged RDM packets, cleared with a SET
        if (parameters.Contains(ERDM_Parameter.COMMS_STATUS))
            _modules.Add(typeof(CommsStatusModule));

        // 0x0016 TEST_DATA (E1.37-5-2024)
        // test of the RDM line: a pattern of a given length, data sent back
        if (parameters.Contains(ERDM_Parameter.TEST_DATA))
            _modules.Add(typeof(TestDataModule));

        // 0x0017 COMMS_STATUS_NSC (E1.37-5-2024)
        // statistics of the DMX packets received, cleared with a SET
        if (parameters.Contains(ERDM_Parameter.COMMS_STATUS_NSC))
            _modules.Add(typeof(CommsStatusNscModule));

        // 0x0030 STATUS_MESSAGES, 0x0031 STATUS_ID_DESCRIPTION, 0x0032 CLEAR_STATUS_ID (E1.20-2010)
        // status messages of the device and its sub-devices, their texts and clearing them
        if (parameters.Contains(ERDM_Parameter.STATUS_MESSAGES) ||
            parameters.Contains(ERDM_Parameter.STATUS_ID_DESCRIPTION) ||
            parameters.Contains(ERDM_Parameter.CLEAR_STATUS_ID))
            _modules.Add(typeof(StatusMessagesModule));

        // 0x0033 SUB_DEVICE_STATUS_REPORT_THRESHOLD (E1.20-2010)
        // from which status type a sub device reports its messages
        if (parameters.Contains(ERDM_Parameter.SUB_DEVICE_STATUS_REPORT_THRESHOLD))
            _modules.Add(typeof(SubDeviceStatusReportThresholdModule));

        // 0x0034 QUEUED_MESSAGE_SENSOR_SUBSCRIBE (E1.20-2025)
        // the sensors whose values come by queued messages
        if (parameters.Contains(ERDM_Parameter.QUEUED_MESSAGE_SENSOR_SUBSCRIBE))
            _modules.Add(typeof(QueuedMessageSensorSubscribeModule));

        // 0x0052 METADATA_PARAMETER_VERSION (E1.37-5-2024)
        // the version of the define of each manufacturer specific parameter
        if (parameters.Contains(ERDM_Parameter.METADATA_PARAMETER_VERSION))
            _modules.Add(typeof(MetadataParameterVersionModule));

        // 0x0053 METADATA_JSON (E1.37-5-2024)
        // JSON metadata of manufacturer specific parameters
        if (parameters.Contains(ERDM_Parameter.METADATA_JSON))
            _modules.Add(typeof(MetadataJsonModule));

        // 0x0054 METADATA_JSON_URL (E1.37-5-2024)
        // where the JSON metadata can be downloaded
        if (parameters.Contains(ERDM_Parameter.METADATA_JSON_URL))
            _modules.Add(typeof(MetadataJsonUrlModule));

        // 0x0055 SUPPORTED_PARAMETERS_ENHANCED (E1.20-2025)
        // the supported parameters with their commands (GET, SET)
        if (parameters.Contains(ERDM_Parameter.SUPPORTED_PARAMETERS_ENHANCED))
            _modules.Add(typeof(SupportedParametersEnhancedModule));

        // 0x0056 CONTROLLER_FLAG_SUPPORT (E1.20-2025)
        // the flags of the controller the device understands
        if (parameters.Contains(ERDM_Parameter.CONTROLLER_FLAG_SUPPORT))
            _modules.Add(typeof(ControllerFlagSupportModule));

        // 0x0057 NACK_DESCRIPTION (E1.20-2025)
        // the text of a NACK reason, above all of a manufacturer specific one
        if (parameters.Contains(ERDM_Parameter.NACK_DESCRIPTION))
            _modules.Add(typeof(NackDescriptionModule));

        // 0x0058 PACKED_PID_SUB, 0x0059 PACKED_PID_INDEX (E1.20-2025)
        // one parameter of many sub-devices, or many indices of one parameter, in one message
        if (parameters.Contains(ERDM_Parameter.PACKED_PID_SUB) || parameters.Contains(ERDM_Parameter.PACKED_PID_INDEX))
            _modules.Add(typeof(PackedPidModule));

        // 0x005A ENUM_LABEL (E1.20-2025)
        // the labels of the values of a manufacturer specific parameter of the data type ENUMERATION
        if (parameters.Contains(ERDM_Parameter.ENUM_LABEL))
            _modules.Add(typeof(EnumLabelModule));

        // 0x0060 DEVICE_INFO (E1.20-2010)
        // model, footprint, personality, start address, sub-devices and sensors
        if (parameters.Contains(ERDM_Parameter.DEVICE_INFO))
            _modules.Add(typeof(DeviceInfoModule));

        // 0x0070 PRODUCT_DETAIL_ID_LIST (E1.20-2010)
        // what kind of product the device is (lamp, LED, ...)
        if (parameters.Contains(ERDM_Parameter.PRODUCT_DETAIL_ID_LIST))
            _modules.Add(typeof(ProductDetailIdListModule));

        // 0x0080 DEVICE_MODEL_DESCRIPTION (E1.20-2010)
        // model name
        if (parameters.Contains(ERDM_Parameter.DEVICE_MODEL_DESCRIPTION))
            _modules.Add(typeof(DeviceModelDescriptionModule));

        // 0x0081 MANUFACTURER_LABEL (E1.20-2010)
        // manufacturer name
        if (parameters.Contains(ERDM_Parameter.MANUFACTURER_LABEL))
            _modules.Add(typeof(ManufacturerLabelModule));

        // 0x0082 DEVICE_LABEL (E1.20-2010)
        // label the user gives the device
        if (parameters.Contains(ERDM_Parameter.DEVICE_LABEL))
            _modules.Add(typeof(DeviceLabelModule));

        // 0x0090 FACTORY_DEFAULTS (E1.20-2010)
        // back to factory defaults
        if (parameters.Contains(ERDM_Parameter.FACTORY_DEFAULTS))
            _modules.Add(typeof(FactoryDefaultsModule));

        // 0x00A0 LANGUAGE_CAPABILITIES, 0x00B0 LANGUAGE (E1.20-2010)
        // language of the texts and the languages the device knows
        if (parameters.Contains(ERDM_Parameter.LANGUAGE) ||
            parameters.Contains(ERDM_Parameter.LANGUAGE_CAPABILITIES))
            _modules.Add(typeof(LanguageModule));

        // 0x00C0 SOFTWARE_VERSION_LABEL (E1.20-2010)
        // software version as text
        if (parameters.Contains(ERDM_Parameter.SOFTWARE_VERSION_LABEL))
            _modules.Add(typeof(SoftwareVersionModule));

        // 0x00C1 BOOT_SOFTWARE_VERSION_ID, 0x00C2 BOOT_SOFTWARE_VERSION_LABEL (E1.20-2010)
        // boot software version as number and text
        if (parameters.Contains(ERDM_Parameter.BOOT_SOFTWARE_VERSION_ID) ||
            parameters.Contains(ERDM_Parameter.BOOT_SOFTWARE_VERSION_LABEL))
            _modules.Add(typeof(BootSoftwareVersionModule));

        // 0x00D0 MANUFACTURER_URL (E1.37-5-2024)
        // web page of the manufacturer
        if (parameters.Contains(ERDM_Parameter.MANUFACTURER_URL))
            _modules.Add(typeof(ManufacturerUrlModule));

        // 0x00D1 PRODUCT_URL (E1.37-5-2024)
        // web page of the product
        if (parameters.Contains(ERDM_Parameter.PRODUCT_URL))
            _modules.Add(typeof(ProductUrlModule));

        // 0x00D2 FIRMWARE_URL (E1.37-5-2024)
        // where the firmware can be downloaded
        if (parameters.Contains(ERDM_Parameter.FIRMWARE_URL))
            _modules.Add(typeof(FirmwareUrlModule));

        // 0x00D3 SERIAL_NUMBER (E1.37-5-2024)
        // serial number
        if (parameters.Contains(ERDM_Parameter.SERIAL_NUMBER))
            _modules.Add(typeof(SerialNumberModule));

        // 0x00D4 DEVICE_INFO_OFFSTAGE (E1.37-5-2024)
        // DEVICE_INFO in another personality, without switching to it
        if (parameters.Contains(ERDM_Parameter.DEVICE_INFO_OFFSTAGE))
            _modules.Add(typeof(DeviceInfoOffstageModule));

        // 0x00E0 DMX_PERSONALITY, 0x00E1 DMX_PERSONALITY_DESCRIPTION (E1.20-2010)
        // DMX mode and the descriptions of all modes
        if (parameters.Contains(ERDM_Parameter.DMX_PERSONALITY) ||
            parameters.Contains(ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION))
            _modules.Add(typeof(DMX_PersonalityModule));

        // 0x00E2 DMX_PERSONALITY_ID (E1.37-5-2024)
        // fixed ID of each personality, the same in every software version
        if (parameters.Contains(ERDM_Parameter.DMX_PERSONALITY_ID))
            _modules.Add(typeof(DMXPersonalityIdModule));

        // 0x00F0 DMX_START_ADDRESS (E1.20-2010)
        // DMX start address
        if (parameters.Contains(ERDM_Parameter.DMX_START_ADDRESS))
            _modules.Add(typeof(DMX_StartAddressModule));

        // 0x0120 SLOT_INFO, 0x0121 SLOT_DESCRIPTION, 0x0122 DEFAULT_SLOT_VALUE (E1.20-2010)
        // what each DMX slot does and its default value
        if (parameters.Contains(ERDM_Parameter.SLOT_INFO) ||
            parameters.Contains(ERDM_Parameter.SLOT_DESCRIPTION) ||
            parameters.Contains(ERDM_Parameter.DEFAULT_SLOT_VALUE))
            _modules.Add(typeof(SlotsModule));

        // 0x0140 DMX_BLOCK_ADDRESS (E1.37-1-2012)
        // base address of all sub-devices one after the other
        if (parameters.Contains(ERDM_Parameter.DMX_BLOCK_ADDRESS))
            _modules.Add(typeof(DMXBlockAddressModule));

        // 0x0141 DMX_FAIL_MODE (E1.37-1-2012)
        // what the device does when DMX is lost
        if (parameters.Contains(ERDM_Parameter.DMX_FAIL_MODE))
            _modules.Add(typeof(DMXFailModeModule));

        // 0x0142 DMX_STARTUP_MODE (E1.37-1-2012)
        // what the device does when it starts without DMX
        if (parameters.Contains(ERDM_Parameter.DMX_STARTUP_MODE))
            _modules.Add(typeof(DMXStartupModeModule));

        // 0x0200 SENSOR_DEFINITION (E1.20-2010)
        // sensor definitions and values
        if (parameters.Contains(ERDM_Parameter.SENSOR_DEFINITION))
            _modules.Add(typeof(SensorsModule));

        // 0x0340 DIMMER_INFO, 0x0341 MINIMUM_LEVEL, 0x0342 MAXIMUM_LEVEL (E1.37-1-2012)
        // dimmer range and the lowest and highest level
        // a device can support a part of the dimmer only (e.g. DIMMER_INFO and MAXIMUM_LEVEL)
        if (parameters.Contains(ERDM_Parameter.DIMMER_INFO) ||
            parameters.Contains(ERDM_Parameter.MINIMUM_LEVEL) ||
            parameters.Contains(ERDM_Parameter.MAXIMUM_LEVEL))
            _modules.Add(typeof(DimmerModule));

        // 0x0343 CURVE (E1.37-1-2012)
        // dimmer curve
        if (parameters.Contains(ERDM_Parameter.CURVE))
            _modules.Add(typeof(CurveModule));

        // 0x0345 OUTPUT_RESPONSE_TIME (E1.37-1-2012)
        // how fast the output follows DMX
        if (parameters.Contains(ERDM_Parameter.OUTPUT_RESPONSE_TIME))
            _modules.Add(typeof(OutputResponseTimeModule));

        // 0x0347 MODULATION_FREQUENCY (E1.37-1-2012)
        // PWM frequency
        if (parameters.Contains(ERDM_Parameter.MODULATION_FREQUENCY))
            _modules.Add(typeof(ModulationFrequencyModule));

        // 0x0400 DEVICE_HOURS (E1.20-2010)
        // operating hours
        if (parameters.Contains(ERDM_Parameter.DEVICE_HOURS))
            _modules.Add(typeof(DeviceHoursModule));

        // 0x0401 LAMP_HOURS (E1.20-2010)
        // lamp hours
        if (parameters.Contains(ERDM_Parameter.LAMP_HOURS))
            _modules.Add(typeof(LampHoursModule));

        // 0x0402 LAMP_STRIKES (E1.20-2010)
        // lamp strikes
        if (parameters.Contains(ERDM_Parameter.LAMP_STRIKES))
            _modules.Add(typeof(LampStrikesModule));

        // 0x0403 LAMP_STATE (E1.20-2010)
        // lamp on, off, strike, standby
        if (parameters.Contains(ERDM_Parameter.LAMP_STATE))
            _modules.Add(typeof(LampStateModule));

        // 0x0404 LAMP_ON_MODE (E1.20-2010)
        // when the lamp is switched on
        if (parameters.Contains(ERDM_Parameter.LAMP_ON_MODE))
            _modules.Add(typeof(LampOnModeModule));

        // 0x0405 DEVICE_POWER_CYCLES (E1.20-2010)
        // number of power cycles
        if (parameters.Contains(ERDM_Parameter.DEVICE_POWER_CYCLES))
            _modules.Add(typeof(DevicePowerCyclesModule));

        // 0x0440 BURN_IN (E1.37-1-2012)
        // lamp burn-in hours left
        if (parameters.Contains(ERDM_Parameter.BURN_IN))
            _modules.Add(typeof(BurnInModule));

        // 0x0500 DISPLAY_INVERT (E1.20-2010)
        // display upside down
        if (parameters.Contains(ERDM_Parameter.DISPLAY_INVERT))
            _modules.Add(typeof(DisplayInvertModule));

        // 0x0501 DISPLAY_LEVEL (E1.20-2010)
        // display brightness
        if (parameters.Contains(ERDM_Parameter.DISPLAY_LEVEL))
            _modules.Add(typeof(DisplayLevelModule));

        // 0x0600 PAN_INVERT (E1.20-2010)
        // pan inverted
        if (parameters.Contains(ERDM_Parameter.PAN_INVERT))
            _modules.Add(typeof(PanInvertModule));

        // 0x0601 TILT_INVERT (E1.20-2010)
        // tilt inverted
        if (parameters.Contains(ERDM_Parameter.TILT_INVERT))
            _modules.Add(typeof(TiltInvertModule));

        // 0x0602 PAN_TILT_SWAP (E1.20-2010)
        // pan and tilt swapped
        if (parameters.Contains(ERDM_Parameter.PAN_TILT_SWAP))
            _modules.Add(typeof(PanTiltSwapModule));

        // 0x0603 REAL_TIME_CLOCK (E1.20-2010)
        // clock of the device
        if (parameters.Contains(ERDM_Parameter.REAL_TIME_CLOCK))
            _modules.Add(typeof(RealTimeClockModule));

        // 0x0640 LOCK_PIN, 0x0641 LOCK_STATE (E1.37-1-2012)
        // PIN and lock state of the device
        if (parameters.Contains(ERDM_Parameter.LOCK_PIN) ||
            parameters.Contains(ERDM_Parameter.LOCK_STATE))
            _modules.Add(typeof(LockModule));

        // 0x0650 SHIPPING_LOCK (E1.37-5-2024)
        // transport lock of moving parts
        if (parameters.Contains(ERDM_Parameter.SHIPPING_LOCK))
            _modules.Add(typeof(ShippingLockModule));

        // 0x0651 LIST_TAGS (E1.37-5-2024)
        // tags the user gives the device
        if (parameters.Contains(ERDM_Parameter.LIST_TAGS))
            _modules.Add(typeof(TagsModule));

        // 0x0656 DEVICE_UNIT_NUMBER (E1.37-5-2024)
        // unit number the user gives the device
        if (parameters.Contains(ERDM_Parameter.DEVICE_UNIT_NUMBER))
            _modules.Add(typeof(DeviceUnitNumberModule));

        // 0x0700 LIST_INTERFACES (E1.37-2-2015)
        // network interfaces with their addresses
        if (parameters.Contains(ERDM_Parameter.LIST_INTERFACES))
            _modules.Add(typeof(InterfaceModule));

        // 0x070A IPV4_DEFAULT_ROUTE, 0x070B DNS_IPV4_NAME_SERVER, 0x070C DNS_HOSTNAME, 0x070D DNS_DOMAIN_NAME (E1.37-2-2015)
        // default route, name servers, host and domain name
        if (parameters.Contains(ERDM_Parameter.IPV4_DEFAULT_ROUTE) ||
            parameters.Contains(ERDM_Parameter.DNS_IPV4_NAME_SERVER) ||
            parameters.Contains(ERDM_Parameter.DNS_HOSTNAME) ||
            parameters.Contains(ERDM_Parameter.DNS_DOMAIN_NAME))
            _modules.Add(typeof(DnsModule));

        // 0x0800 COMPONENT_SCOPE (E1.33-2019)
        // RDMnet scopes and the static broker address
        if (parameters.Contains(ERDM_Parameter.COMPONENT_SCOPE))
            _modules.Add(typeof(ComponentScopeModule));

        // 0x0801 SEARCH_DOMAIN (E1.33-2019)
        // DNS domain in which the broker is looked for
        if (parameters.Contains(ERDM_Parameter.SEARCH_DOMAIN))
            _modules.Add(typeof(SearchDomainModule));

        // 0x0802 TCP_COMMS_STATUS (E1.33-2019)
        // TCP connection to the broker per scope
        if (parameters.Contains(ERDM_Parameter.TCP_COMMS_STATUS))
            _modules.Add(typeof(TCPCommsStatusModule));

        // 0x0803 BROKER_STATUS (E1.33-2019)
        // state of a broker, switchable if allowed
        if (parameters.Contains(ERDM_Parameter.BROKER_STATUS))
            _modules.Add(typeof(BrokerStatusModule));

        // 0x0900 ENDPOINT_LIST (E1.37-7-2019)
        // endpoints of a gateway with their universes and responders
        if (parameters.Contains(ERDM_Parameter.ENDPOINT_LIST))
            _modules.Add(typeof(EndpointsModule));

        // 0x1000 IDENTIFY_DEVICE (E1.20-2010)
        // identify (blink) the device
        if (parameters.Contains(ERDM_Parameter.IDENTIFY_DEVICE))
            _modules.Add(typeof(IdentifyDeviceModule));

        // 0x1001 RESET_DEVICE (E1.20-2010)
        // warm or cold reset
        if (parameters.Contains(ERDM_Parameter.RESET_DEVICE))
            _modules.Add(typeof(ResetDeviceModule));

        // 0x1010 POWER_STATE (E1.20-2010)
        // full, shutdown, standby
        if (parameters.Contains(ERDM_Parameter.POWER_STATE))
            _modules.Add(typeof(PowerStateModule));

        // 0x1020 PERFORM_SELFTEST, 0x1021 SELF_TEST_DESCRIPTION, 0x1022 SELFTEST_ENHANCED (E1.20-2010)
        // self tests, their descriptions and progress
        if (parameters.Contains(ERDM_Parameter.PERFORM_SELFTEST) ||
            parameters.Contains(ERDM_Parameter.SELF_TEST_DESCRIPTION) ||
            parameters.Contains(ERDM_Parameter.SELFTEST_ENHANCED))
            _modules.Add(typeof(SelfTestsModule));

        // 0x1030 CAPTURE_PRESET, 0x1031 PRESET_PLAYBACK, 0x1041 PRESET_INFO, 0x1042 PRESET_STATUS, 0x1043 PRESET_MERGEMODE (E1.20-2010 / E1.37-1-2012)
        // scenes the device stores and plays back; the E1.37-1 module adds info, status and merge mode
        // a device can support a part of the presets only (seen: LumiSplit with CAPTURE_PRESET, PRESET_INFO and PRESET_STATUS, without PRESET_PLAYBACK)
        if (parameters.Contains(ERDM_Parameter.PRESET_PLAYBACK) ||
            parameters.Contains(ERDM_Parameter.CAPTURE_PRESET) ||
            parameters.Contains(ERDM_Parameter.PRESET_INFO) ||
            parameters.Contains(ERDM_Parameter.PRESET_STATUS) ||
            parameters.Contains(ERDM_Parameter.PRESET_MERGEMODE))
        {
            if (parameters.Contains(ERDM_Parameter.PRESET_INFO) ||
                parameters.Contains(ERDM_Parameter.PRESET_STATUS) ||
                parameters.Contains(ERDM_Parameter.PRESET_MERGEMODE))
                _modules.Add(typeof(PresetsModule_E1_37_1_2012));
            else
                _modules.Add(typeof(PresetsModule));
        }

        // 0x1040 IDENTIFY_MODE (E1.37-1-2012)
        // quiet or loud identify
        if (parameters.Contains(ERDM_Parameter.IDENTIFY_MODE))
            _modules.Add(typeof(IdentifyModeModule));

        // 0x1044 POWER_ON_SELF_TEST (E1.37-1-2012)
        // self test at power on
        if (parameters.Contains(ERDM_Parameter.POWER_ON_SELF_TEST))
            _modules.Add(typeof(PowerOnSelfTestModule));

        // 0x1050 IDENTIFY_TIMEOUT (E1.37-5-2024)
        // time after which identify stops
        if (parameters.Contains(ERDM_Parameter.IDENTIFY_TIMEOUT))
            _modules.Add(typeof(IdentifyTimeoutModule));

        // 0x1051 POWER_OFF_READY (E1.37-5-2024)
        // whether the device may be switched off
        if (parameters.Contains(ERDM_Parameter.POWER_OFF_READY))
            _modules.Add(typeof(PowerOffReadyModule));

        // 0x1200 FTC_INITIATE (E1.37-4-2026)
        // up- and download of files (firmware, ...)
        // E1.37-4: a device that transfers files has FTC_INITIATE (upload and download)
        if (parameters.Contains(ERDM_Parameter.FTC_INITIATE))
            _modules.Add(typeof(FileTransferModule));

        modules = _modules;
        return true;
    }
}