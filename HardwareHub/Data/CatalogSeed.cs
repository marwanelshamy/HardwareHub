using System.Globalization;
using System.Text.Json;
using HardwareHub.Models;
using Microsoft.EntityFrameworkCore;

namespace HardwareHub.Data
{
    // The store catalog: categories with their visual identity, brands, and a few hundred parts.
    // Idempotent: categories are matched by slug, brands by name, products by SKU.
    public static class CatalogSeed
    {
        private record Cat(string Slug, string En, string Ar, string Glyph, string Designator, string? Parent, int Sort, string BlurbEn, string BlurbAr);
        private record Item(string Cat, string En, string Ar, string Brand, decimal Price, string Specs, bool Featured = false, string? Desc = null);

        private static readonly Cat[] Categories =
        {
            new("microcontrollers", "Microcontrollers & Boards", "المتحكمات واللوحات", "board", "U", null, 1, "Development boards and microcontrollers to be the brain of your project.", "لوحات تطوير ومتحكمات تكون عقل مشروعك."),
            new("arduino-boards", "Arduino Boards", "لوحات أردوينو", "board", "U", "microcontrollers", 1, "Arduino and compatible boards, ready for the Arduino IDE.", "لوحات أردوينو والمتوافقة معها، جاهزة لبيئة Arduino IDE."),
            new("esp32-boards", "ESP32 & ESP8266", "لوحات ESP32 و ESP8266", "board", "U", "microcontrollers", 2, "Wi-Fi and Bluetooth boards for connected projects.", "لوحات بواي فاي وبلوتوث لمشاريع إنترنت الأشياء."),
            new("single-board-computers", "Raspberry Pi & SBCs", "راسبيري باي والحواسيب المصغرة", "board", "U", "microcontrollers", 3, "Single-board computers that run a full operating system.", "حواسيب على لوحة واحدة تشغّل نظام تشغيل كامل."),
            new("stm32-boards", "STM32 & Other MCUs", "STM32 ومتحكمات أخرى", "board", "U", "microcontrollers", 4, "ARM, RP2040 and other microcontroller boards.", "لوحات ARM و RP2040 ومتحكمات أخرى."),

            new("sensors", "Sensors", "الحساسات", "sensor", "U", null, 2, "Measure the world: motion, heat, light, distance and more.", "قِس العالم حواليك: حركة، حرارة، ضوء، مسافة وأكتر."),
            new("motion-sensors", "Motion & IMU", "الحركة والقصور الذاتي", "sensor", "U", "sensors", 1, "Accelerometers, gyroscopes and motion detectors.", "حساسات تسارع وجيروسكوب وكشف حركة."),
            new("environmental-sensors", "Temperature & Environment", "الحرارة والبيئة", "sensor", "U", "sensors", 2, "Temperature, humidity and pressure sensors.", "حساسات حرارة ورطوبة وضغط."),
            new("distance-sensors", "Distance & Proximity", "المسافة والقرب", "sensor", "U", "sensors", 3, "Ultrasonic, infrared and time-of-flight ranging.", "قياس المسافة بالموجات فوق الصوتية والأشعة تحت الحمراء."),
            new("light-sensors", "Light & Color", "الضوء والألوان", "sensor", "U", "sensors", 4, "Light level, color and UV sensing.", "قياس شدة الضوء والألوان والأشعة فوق البنفسجية."),
            new("gas-sensors", "Gas & Air Quality", "الغازات وجودة الهواء", "sensor", "U", "sensors", 5, "MQ series and air-quality sensors.", "حساسات سلسلة MQ وجودة الهواء."),
            new("electrical-sensors", "Current, Voltage & Force", "التيار والجهد والقوة", "sensor", "U", "sensors", 6, "Current, voltage, weight and touch sensing.", "قياس التيار والجهد والوزن واللمس."),

            new("displays", "Displays", "الشاشات", "display", "DS", null, 3, "Screens and indicators to show what your project is doing.", "شاشات ومؤشرات تعرض اللي مشروعك بيعمله."),
            new("lcd-displays", "Character LCD", "شاشات LCD حروف", "display", "DS", "displays", 1, "Classic character LCDs with optional I2C backpack.", "شاشات LCD كلاسيكية مع موديول I2C اختياري."),
            new("oled-displays", "OLED", "شاشات OLED", "display", "DS", "displays", 2, "Crisp, self-lit OLED screens.", "شاشات OLED واضحة ومضيئة ذاتيًا."),
            new("tft-displays", "TFT & Touch", "شاشات TFT ولمس", "display", "DS", "displays", 3, "Full-color TFT screens, some with touch.", "شاشات TFT ملونة، بعضها باللمس."),
            new("led-displays", "7-Segment & Matrix", "سفن سيجمنت ومصفوفات", "display", "DS", "displays", 4, "Segment displays and LED matrices.", "شاشات سفن سيجمنت ومصفوفات LED."),

            new("motors", "Motors & Drivers", "المحركات والدرايفرات", "motor", "M", null, 4, "Make things move: motors, servos, steppers and their drivers.", "خلّي الحاجة تتحرك: محركات وسيرفو وستيبر ودرايفرات."),
            new("dc-motors", "DC & Gear Motors", "محركات DC ومحركات بجيربوكس", "motor", "M", "motors", 1, "DC motors and geared motors for robots and wheels.", "محركات DC ومحركات بجيربوكس للروبوتات."),
            new("servo-motors", "Servo Motors", "محركات سيرفو", "servo", "M", "motors", 2, "Position-controlled servos.", "محركات سيرفو بتحكم في الزاوية."),
            new("stepper-motors", "Stepper Motors", "محركات ستيبر", "motor", "M", "motors", 3, "Precise stepper motors for CNC and 3D printers.", "محركات ستيبر دقيقة للـ CNC والطابعات ثلاثية الأبعاد."),
            new("motor-drivers", "Motor Drivers", "درايفرات المحركات", "ic", "U", "motors", 4, "H-bridges and stepper drivers.", "دوائر H-Bridge ودرايفرات ستيبر."),
            new("pumps-actuators", "Pumps, Fans & Solenoids", "طلمبات ومراوح وسولينويد", "motor", "M", "motors", 5, "Pumps, fans, solenoids and vibration motors.", "طلمبات ومراوح وسولينويد وموتور اهتزاز."),

            new("wireless", "Wireless & Communication", "الاتصالات اللاسلكية", "wireless", "U", null, 5, "Radios and interface modules to connect everything.", "موديولات راديو وواجهات اتصال لربط كل حاجة."),
            new("wifi-bluetooth", "Wi-Fi & Bluetooth", "واي فاي وبلوتوث", "wireless", "U", "wireless", 1, "Wi-Fi and Bluetooth modules.", "موديولات واي فاي وبلوتوث."),
            new("rf-lora", "RF, LoRa & RFID", "راديو ولورا و RFID", "wireless", "U", "wireless", 2, "Long-range radio, RF links and RFID readers.", "راديو بعيد المدى ووصلات RF وقارئات RFID."),
            new("gsm-gps", "GSM & GPS", "GSM و GPS", "wireless", "U", "wireless", 3, "Cellular and satellite positioning modules.", "موديولات اتصال خلوي وتحديد مواقع."),
            new("interface-modules", "Interface & Converters", "واجهات ومحولات", "ic", "U", "wireless", 4, "USB-serial, level shifters, CAN and RS485.", "محولات USB سيريال ومحولات مستوى و CAN و RS485."),

            new("power", "Power", "الباور والطاقة", "power", "PS", null, 6, "Regulators, converters, batteries and chargers.", "منظمات ومحولات جهد وبطاريات وشواحن."),
            new("voltage-regulators", "Regulators & Converters", "منظمات ومحولات الجهد", "power", "PS", "power", 1, "Buck, boost and linear regulators.", "منظمات خطية ومحولات Buck و Boost."),
            new("batteries", "Batteries & Holders", "البطاريات والحوامل", "battery", "BT", "power", 2, "Rechargeable cells, coin cells and holders.", "بطاريات قابلة للشحن وبطاريات عملة وحوامل."),
            new("chargers-supplies", "Chargers & Supplies", "الشواحن ومصادر الباور", "power", "PS", "power", 3, "Battery chargers, BMS boards and adapters.", "شواحن بطاريات وبوردات حماية ومحولات."),

            new("passives", "Passive Components", "المكونات السلبية", "resistor", "R", null, 7, "Resistors, capacitors, inductors and potentiometers.", "مقاومات ومكثفات وملفات ومقاومات متغيرة."),
            new("resistors", "Resistors", "المقاومات", "resistor", "R", "passives", 1, "1/4 W metal-film resistors, sold in packs of 10.", "مقاومات ميتال فيلم 1/4 وات، العبوة 10 قطع."),
            new("capacitors", "Capacitors", "المكثفات", "capacitor", "C", "passives", 2, "Ceramic and electrolytic capacitors, packs of 10.", "مكثفات سيراميك وإلكتروليتية، العبوة 10 قطع."),
            new("potentiometers", "Potentiometers", "المقاومات المتغيرة", "pot", "RV", "passives", 3, "Rotary and trimmer potentiometers.", "مقاومات متغيرة دوارة وتريمر."),
            new("inductors", "Inductors & Crystals", "الملفات والكريستالات", "capacitor", "L", "passives", 4, "Inductors, crystals and oscillators.", "ملفات وكريستالات ومذبذبات."),

            new("semiconductors", "Semiconductors", "أشباه الموصلات", "ic", "U", null, 8, "Transistors, diodes and integrated circuits.", "ترانزستورات وديودات ودوائر متكاملة."),
            new("transistors", "Transistors & MOSFETs", "الترانزستورات والموسفت", "transistor", "Q", "semiconductors", 1, "BJTs and MOSFETs, packs of 10.", "ترانزستورات وموسفت، العبوة 10 قطع."),
            new("diodes", "Diodes", "الديودات", "diode", "D", "semiconductors", 2, "Rectifier, Schottky and Zener diodes, packs of 10.", "ديودات توحيد وشوتكي وزينر، العبوة 10 قطع."),
            new("integrated-circuits", "Integrated Circuits", "الدوائر المتكاملة", "ic", "U", "semiconductors", 3, "Timers, op-amps, logic and shift registers.", "تايمرات ومكبرات عمليات ودوائر منطقية."),

            new("leds", "LEDs & Lighting", "الليدات والإضاءة", "led", "D", null, 9, "Indicator LEDs, RGB LEDs and addressable strips.", "ليدات إشارة و RGB وشرائط قابلة للبرمجة."),
            new("indicator-leds", "Indicator LEDs", "ليدات إشارة", "led", "D", "leds", 1, "Through-hole LEDs, packs of 20.", "ليدات أرجل، العبوة 20 قطعة."),
            new("addressable-leds", "RGB & Addressable", "ليدات RGB قابلة للبرمجة", "ledstrip", "D", "leds", 2, "WS2812B strips, rings and RGB modules.", "شرائط وحلقات WS2812B وموديولات RGB."),

            new("connectors", "Wires, Connectors & Prototyping", "الأسلاك والكونكتورات", "cable", "J", null, 10, "Breadboards, jumpers, headers and terminals.", "بريدبورد وأسلاك جمبر وهيدرز وتيرمنال."),
            new("breadboards", "Breadboards & PCBs", "بريدبورد وبوردات تجارب", "breadboard", "J", "connectors", 1, "Solderless breadboards and perfboards.", "بريدبورد بدون لحام وبوردات مثقبة."),
            new("jumper-wires", "Jumper Wires & Cables", "أسلاك جمبر وكابلات", "cable", "W", "connectors", 2, "Dupont jumpers, wire spools and USB cables.", "أسلاك دوبونت وبكرات سلك وكابلات USB."),
            new("headers-terminals", "Headers & Terminals", "هيدرز وتيرمنال", "header", "J", "connectors", 3, "Pin headers, JST and screw terminals.", "هيدرز و JST وتيرمنال بمسامير."),

            new("switches-relays", "Switches, Buttons & Relays", "المفاتيح والريليهات", "switch", "SW", null, 11, "Push buttons, toggles, keypads and relay modules.", "أزرار ومفاتيح وكيباد وموديولات ريليه."),
            new("buttons-switches", "Buttons & Switches", "أزرار ومفاتيح", "switch", "SW", "switches-relays", 1, "Tactile buttons, toggles, rockers and keypads.", "أزرار لمس ومفاتيح تبديل وكيباد."),
            new("relays", "Relays", "الريليهات", "relay", "K", "switches-relays", 2, "Relay modules and solid-state relays.", "موديولات ريليه وريليه صلبة."),

            new("tools", "Tools & Equipment", "العدد والأجهزة", "tool", "TL", null, 12, "Soldering, measuring and workshop tools.", "أدوات لحام وقياس وعدة الورشة."),
            new("soldering", "Soldering", "اللحام", "iron", "TL", "tools", 1, "Irons, stations, solder and flux.", "كاوي ومحطات لحام وقصدير وفلكس."),
            new("measuring", "Measuring Instruments", "أجهزة القياس", "meter", "TL", "tools", 2, "Multimeters, oscilloscopes and analyzers.", "ملتيميتر وأوسيلوسكوب ومحللات."),
            new("hand-tools", "Hand Tools", "العدد اليدوية", "tool", "TL", "tools", 3, "Cutters, strippers, tweezers and screwdrivers.", "قصافات وقشارات وملاقط ومفكات."),
        };

        private static readonly string[] Brands =
        {
            "Arduino", "Espressif", "Raspberry Pi", "STMicroelectronics", "Texas Instruments", "Microchip", "Bosch",
            "InvenSense", "Sensirion", "Adafruit", "SparkFun", "DFRobot", "Waveshare", "Seeed Studio", "Generic",
            "Tower Pro", "Nordic", "Semtech", "u-blox", "SIMCom", "Vishay", "onsemi", "Nexperia", "Panasonic",
            "Yageo", "Worldsemi", "Hantek", "Uni-T", "Pinecil", "Wemos", "Allegro", "NXP", "Trinamic", "Songle"
        };

        private static IEnumerable<Item> HandPicked() => new Item[]
        {
            // ---------- Arduino ----------
            new("arduino-boards", "Arduino Uno R3", "أردوينو أونو R3", "Arduino", 650, "MCU=ATmega328P;Voltage=5V;Digital I/O=14;Analog In=6;Flash=32KB;_pins=32;_label=UNO", true, "The classic board to start with: 14 digital pins, 6 analog inputs, USB-B."),
            new("arduino-boards", "Arduino Uno R4 WiFi", "أردوينو أونو R4 واي فاي", "Arduino", 1850, "MCU=RA4M1 + ESP32-S3;Voltage=5V;Wireless=Wi-Fi, BLE;Flash=256KB;_pins=32;_label=R4", true, "Uno form factor with a 32-bit core, Wi-Fi, Bluetooth and a 12x8 LED matrix."),
            new("arduino-boards", "Arduino Nano V3 (CH340)", "أردوينو نانو V3", "Arduino", 320, "MCU=ATmega328P;Voltage=5V;Digital I/O=14;USB=Mini-B;_pins=30;_label=NANO", true, "Breadboard-friendly Uno in a tiny package."),
            new("arduino-boards", "Arduino Nano Every", "أردوينو نانو Every", "Arduino", 900, "MCU=ATmega4809;Voltage=5V;Flash=48KB;USB=Micro-B;_pins=30;_label=EVERY"),
            new("arduino-boards", "Arduino Nano 33 IoT", "أردوينو نانو 33 IoT", "Arduino", 1650, "MCU=SAMD21;Voltage=3.3V;Wireless=Wi-Fi, BLE;IMU=6-axis;_pins=30;_label=33IOT"),
            new("arduino-boards", "Arduino Nano 33 BLE Sense Rev2", "أردوينو نانو 33 BLE Sense", "Arduino", 2600, "MCU=nRF52840;Voltage=3.3V;Sensors=9;Wireless=BLE;_pins=30;_label=SENSE"),
            new("arduino-boards", "Arduino Mega 2560 R3", "أردوينو ميجا 2560", "Arduino", 1100, "MCU=ATmega2560;Voltage=5V;Digital I/O=54;Analog In=16;_pins=64;_label=MEGA", true, "54 digital pins for projects that outgrow the Uno."),
            new("arduino-boards", "Arduino Leonardo", "أردوينو ليوناردو", "Arduino", 700, "MCU=ATmega32U4;Voltage=5V;USB=Native HID;_pins=32;_label=LEO"),
            new("arduino-boards", "Arduino Pro Mini 5V 16MHz", "أردوينو برو ميني", "Arduino", 210, "MCU=ATmega328P;Voltage=5V;Clock=16MHz;Size=18x33mm;_pins=24;_label=PRO"),
            new("arduino-boards", "Arduino Micro", "أردوينو مايكرو", "Arduino", 850, "MCU=ATmega32U4;Voltage=5V;USB=Micro-B;_pins=34;_label=MICRO"),
            new("arduino-boards", "Arduino Due", "أردوينو Due", "Arduino", 1900, "MCU=SAM3X8E;Voltage=3.3V;Clock=84MHz;Digital I/O=54;_pins=64;_label=DUE"),
            new("arduino-boards", "Arduino Uno Sensor Shield V5", "شيلد حساسات لأردوينو أونو", "Generic", 120, "Fits=Uno, Mega;Ports=I2C, Servo;Voltage=5V;_pins=32;_label=SHLD"),
            new("arduino-boards", "Arduino Motor Shield L293D", "شيلد موتور L293D لأردوينو", "Generic", 180, "Fits=Uno, Mega;Motors=4 DC / 2 Stepper;Servo=2;_pins=32;_label=MOTOR"),
            new("arduino-boards", "Arduino Starter Kit (Uno + 200 parts)", "كيت أردوينو للمبتدئين", "Generic", 1450, "Board=Uno R3 compatible;Parts=200+;Projects=30 guided;_pins=32;_label=KIT", true, "Everything to learn Arduino: board, breadboard, sensors, LEDs, motors and wires."),

            // ---------- ESP ----------
            new("esp32-boards", "ESP32-WROOM-32 DevKitC", "ESP32 DevKitC", "Espressif", 380, "Chip=ESP32 dual-core 240MHz;Wireless=Wi-Fi, BT 4.2;Flash=4MB;GPIO=34;_pins=38;_label=ESP32", true, "Dual-core Wi-Fi + Bluetooth board, the workhorse of IoT projects."),
            new("esp32-boards", "ESP32-S3 DevKitC N16R8", "ESP32-S3 DevKitC", "Espressif", 650, "Chip=ESP32-S3;Wireless=Wi-Fi, BLE 5;Flash=16MB;PSRAM=8MB;_pins=44;_label=S3", true),
            new("esp32-boards", "ESP32-C3 SuperMini", "ESP32-C3 سوبر ميني", "Espressif", 210, "Chip=ESP32-C3 RISC-V;Wireless=Wi-Fi, BLE 5;Size=22x18mm;_pins=16;_label=C3"),
            new("esp32-boards", "ESP32-C6 DevKitC", "ESP32-C6 DevKitC", "Espressif", 520, "Chip=ESP32-C6;Wireless=Wi-Fi 6, BLE, Zigbee;Flash=8MB;_pins=32;_label=C6"),
            new("esp32-boards", "ESP32-CAM with OV2640", "ESP32-CAM بكاميرا", "Espressif", 420, "Chip=ESP32;Camera=OV2640 2MP;Storage=microSD;_pins=16;_label=CAM", true, "Wi-Fi camera board for streaming and photo projects."),
            new("esp32-boards", "NodeMCU ESP8266 V3 (CH340)", "NodeMCU ESP8266", "Generic", 230, "Chip=ESP8266;Wireless=Wi-Fi;Flash=4MB;_pins=30;_label=8266"),
            new("esp32-boards", "Wemos D1 Mini ESP8266", "ويموس D1 ميني", "Wemos", 190, "Chip=ESP8266;Wireless=Wi-Fi;Size=34x26mm;_pins=16;_label=D1"),
            new("esp32-boards", "ESP-01S Wi-Fi Module", "موديول ESP-01S", "Espressif", 110, "Chip=ESP8266;Wireless=Wi-Fi;Interface=UART;_pins=8;_label=01S"),
            new("esp32-boards", "LILYGO T-Display ESP32", "ESP32 T-Display", "Generic", 780, "Chip=ESP32;Screen=1.14in IPS;Wireless=Wi-Fi, BT;_pins=24;_label=TDISP"),
            new("esp32-boards", "ESP32 Expansion Board 38-pin", "بورد توسعة ESP32", "Generic", 95, "Fits=ESP32 38-pin;Inputs=Screw terminals;Power=DC jack;_pins=38;_label=EXP"),

            // ---------- SBC ----------
            new("single-board-computers", "Raspberry Pi 5 (8GB)", "راسبيري باي 5 (8 جيجا)", "Raspberry Pi", 6400, "CPU=Cortex-A76 2.4GHz;RAM=8GB;Ports=2x USB3, 2x HDMI;_pins=40;_label=PI5", true, "The fastest Raspberry Pi: quad-core 2.4GHz, PCIe and dual 4K."),
            new("single-board-computers", "Raspberry Pi 5 (4GB)", "راسبيري باي 5 (4 جيجا)", "Raspberry Pi", 4600, "CPU=Cortex-A76 2.4GHz;RAM=4GB;Ports=2x USB3, 2x HDMI;_pins=40;_label=PI5"),
            new("single-board-computers", "Raspberry Pi 4 Model B (4GB)", "راسبيري باي 4 (4 جيجا)", "Raspberry Pi", 3900, "CPU=Cortex-A72 1.8GHz;RAM=4GB;Wireless=Wi-Fi, BT 5;_pins=40;_label=PI4"),
            new("single-board-computers", "Raspberry Pi Zero 2 W", "راسبيري باي زيرو 2 W", "Raspberry Pi", 1450, "CPU=Quad Cortex-A53;RAM=512MB;Wireless=Wi-Fi, BT;_pins=40;_label=ZERO2"),
            new("single-board-computers", "Raspberry Pi Pico", "راسبيري باي بيكو", "Raspberry Pi", 280, "Chip=RP2040;Clock=133MHz;Flash=2MB;_pins=40;_label=PICO", true),
            new("single-board-computers", "Raspberry Pi Pico W", "راسبيري باي بيكو W", "Raspberry Pi", 420, "Chip=RP2040;Wireless=Wi-Fi, BLE;Flash=2MB;_pins=40;_label=PICOW"),
            new("single-board-computers", "Raspberry Pi Pico 2", "راسبيري باي بيكو 2", "Raspberry Pi", 330, "Chip=RP2350;Clock=150MHz;Flash=4MB;_pins=40;_label=PICO2"),
            new("single-board-computers", "Raspberry Pi Camera Module 3", "كاميرا راسبيري باي 3", "Raspberry Pi", 1900, "Sensor=IMX708 12MP;Focus=Auto;Interface=CSI;_pins=15;_label=CAM3"),
            new("single-board-computers", "Raspberry Pi 27W USB-C Power Supply", "باور سبلاي راسبيري باي 27 وات", "Raspberry Pi", 850, "Output=5.1V 5A;Connector=USB-C;Fits=Pi 5;_pins=4;_label=PSU"),
            new("single-board-computers", "Raspberry Pi 5 Active Cooler", "مبرد راسبيري باي 5", "Raspberry Pi", 330, "Type=Fan + heatsink;Fits=Pi 5;Control=PWM;_pins=4;_label=FAN"),

            // ---------- STM32 & others ----------
            new("stm32-boards", "STM32F103C8T6 Blue Pill", "STM32 بلو بيل", "STMicroelectronics", 230, "Core=Cortex-M3 72MHz;Flash=64KB;Voltage=3.3V;_pins=40;_label=F103"),
            new("stm32-boards", "STM32F411 Black Pill", "STM32 بلاك بيل", "STMicroelectronics", 420, "Core=Cortex-M4 100MHz;Flash=512KB;USB=USB-C;_pins=40;_label=F411"),
            new("stm32-boards", "STM32 Nucleo-F446RE", "STM32 نيوكليو F446RE", "STMicroelectronics", 1350, "Core=Cortex-M4 180MHz;Flash=512KB;Debugger=ST-LINK;_pins=64;_label=F446"),
            new("stm32-boards", "ST-LINK V2 Programmer", "مبرمجة ST-LINK V2", "Generic", 180, "Targets=STM32, STM8;Interface=SWD;USB=Type-A;_pins=10;_label=STLNK"),
            new("stm32-boards", "Seeed XIAO ESP32-S3", "سيد شاو ESP32-S3", "Seeed Studio", 520, "Chip=ESP32-S3;Size=21x17mm;Wireless=Wi-Fi, BLE;_pins=14;_label=XIAO"),
            new("stm32-boards", "Seeed XIAO RP2040", "سيد شاو RP2040", "Seeed Studio", 360, "Chip=RP2040;Size=21x17mm;USB=USB-C;_pins=14;_label=XIAO"),
            new("stm32-boards", "Adafruit Feather nRF52840", "أدافروت فيذر nRF52840", "Adafruit", 1450, "Chip=nRF52840;Wireless=BLE 5;Charger=LiPo;_pins=28;_label=FTHR"),
            new("stm32-boards", "Teensy 4.1", "تينزي 4.1", "Generic", 2900, "Core=Cortex-M7 600MHz;Flash=8MB;Ethernet=Yes;_pins=48;_label=T4.1"),
            new("stm32-boards", "ATtiny85 Digispark USB", "ديجي سبارك ATtiny85", "Generic", 120, "MCU=ATtiny85;Flash=8KB;USB=Built-in;_pins=8;_label=T85"),
            new("stm32-boards", "USBasp AVR Programmer", "مبرمجة USBasp", "Generic", 160, "Targets=AVR;Header=10-pin ISP;Voltage=3.3V / 5V;_pins=10;_label=ASP"),

            // ---------- Motion ----------
            new("motion-sensors", "MPU-9250 9-Axis IMU", "حساس MPU-9250 تسع محاور", "InvenSense", 380, "Axes=9;Interface=I2C, SPI;Voltage=3.3V;_label=9250"),
            new("motion-sensors", "BNO055 Absolute Orientation", "حساس اتجاه BNO055", "Bosch", 1250, "Axes=9 + fusion;Interface=I2C;Output=Quaternion;_label=BNO"),
            new("motion-sensors", "ADXL345 Accelerometer", "حساس تسارع ADXL345", "Generic", 140, "Axes=3;Range=±16g;Interface=I2C, SPI;_label=345"),
            new("motion-sensors", "HC-SR501 PIR Motion Sensor", "حساس حركة PIR HC-SR501", "Generic", 65, "Range=7m;Angle=120°;Output=Digital;_label=PIR", true),
            new("motion-sensors", "RCWL-0516 Microwave Radar", "حساس رادار RCWL-0516", "Generic", 55, "Range=7m;Through=Walls, plastic;Output=Digital;_label=RADAR"),
            new("motion-sensors", "SW-420 Vibration Sensor", "حساس اهتزاز SW-420", "Generic", 35, "Type=Spring switch;Output=Digital;Voltage=3.3-5V;_label=VIB"),
            new("motion-sensors", "Tilt Ball Switch Module", "موديول حساس ميل", "Generic", 25, "Type=Ball switch;Output=Digital;Voltage=3.3-5V;_label=TILT"),
            new("motion-sensors", "LSM6DS3 6-Axis IMU", "حساس LSM6DS3", "STMicroelectronics", 260, "Axes=6;Interface=I2C, SPI;Pedometer=Yes;_label=LSM6"),
            new("motion-sensors", "Rotary Encoder KY-040", "إنكودر دوار KY-040", "Generic", 45, "Pulses=20 / rev;Push=Yes;Output=Quadrature;_label=ENC"),

            // ---------- Environment ----------
            new("environmental-sensors", "DHT22 Temperature & Humidity", "حساس حرارة ورطوبة DHT22", "Generic", 190, "Range=-40 to 80°C;Humidity=0-100%;Accuracy=±0.5°C;_label=DHT22", true),
            new("environmental-sensors", "DHT11 Temperature & Humidity", "حساس حرارة ورطوبة DHT11", "Generic", 70, "Range=0 to 50°C;Humidity=20-90%;Accuracy=±2°C;_label=DHT11"),
            new("environmental-sensors", "BME280 Pressure, Temp & Humidity", "حساس BME280 ضغط وحرارة ورطوبة", "Bosch", 260, "Pressure=300-1100hPa;Interface=I2C, SPI;Voltage=3.3V;_label=BME", true),
            new("environmental-sensors", "BMP280 Barometric Pressure", "حساس ضغط BMP280", "Bosch", 110, "Pressure=300-1100hPa;Interface=I2C, SPI;Altitude=±1m;_label=BMP"),
            new("environmental-sensors", "BME680 Air Quality & Environment", "حساس BME680", "Bosch", 720, "Measures=Gas, temp, humidity, pressure;Interface=I2C;_label=680"),
            new("environmental-sensors", "DS18B20 Waterproof Probe", "حساس حرارة DS18B20 ضد الماء", "Generic", 85, "Range=-55 to 125°C;Interface=1-Wire;Cable=1m;_label=18B20"),
            new("environmental-sensors", "SHT31 Temperature & Humidity", "حساس SHT31", "Sensirion", 340, "Accuracy=±0.3°C;Humidity=±2%;Interface=I2C;_label=SHT31"),
            new("environmental-sensors", "MAX6675 K-Type Thermocouple", "حساس حرارة MAX6675 بثرموكبل", "Generic", 160, "Range=0 to 1024°C;Interface=SPI;Probe=K-type;_label=6675"),
            new("environmental-sensors", "LM35 Temperature Sensor", "حساس حرارة LM35", "Texas Instruments", 30, "Range=-55 to 150°C;Output=10mV/°C;Package=TO-92;_label=LM35"),
            new("environmental-sensors", "Soil Moisture Sensor (Capacitive)", "حساس رطوبة تربة", "Generic", 55, "Type=Capacitive;Output=Analog;Voltage=3.3-5V;_label=SOIL", true),
            new("environmental-sensors", "Rain Drop Sensor Module", "حساس مطر", "Generic", 40, "Output=Analog + Digital;Board=5x4cm;Voltage=3.3-5V;_label=RAIN"),
            new("environmental-sensors", "Water Level Sensor", "حساس مستوى مياه", "Generic", 30, "Output=Analog;Depth=40mm;Voltage=3-5V;_label=WATER"),

            // ---------- Distance ----------
            new("distance-sensors", "HC-SR04 Ultrasonic Sensor", "حساس مسافة HC-SR04", "Generic", 60, "Range=2-400cm;Accuracy=3mm;Voltage=5V;_label=SR04", true, "The classic ultrasonic rangefinder for robots and parking sensors."),
            new("distance-sensors", "JSN-SR04T Waterproof Ultrasonic", "حساس مسافة JSN-SR04T ضد الماء", "Generic", 260, "Range=25-450cm;Probe=Waterproof;Voltage=5V;_label=SR04T"),
            new("distance-sensors", "VL53L0X Time-of-Flight Laser", "حساس ليزر VL53L0X", "STMicroelectronics", 190, "Range=2m;Interface=I2C;Accuracy=±3%;_label=L0X"),
            new("distance-sensors", "VL53L1X Time-of-Flight 4m", "حساس ليزر VL53L1X", "STMicroelectronics", 380, "Range=4m;Interface=I2C;Rate=50Hz;_label=L1X"),
            new("distance-sensors", "Sharp GP2Y0A21 IR Distance", "حساس مسافة شارب GP2Y0A21", "Generic", 230, "Range=10-80cm;Output=Analog;Voltage=5V;_label=SHARP"),
            new("distance-sensors", "TCRT5000 IR Line Tracker", "حساس تتبع خط TCRT5000", "Vishay", 35, "Range=1-25mm;Output=Digital;Use=Line follower;_label=TCRT"),
            new("distance-sensors", "5-Channel IR Line Tracking Module", "حساس تتبع خط 5 قنوات", "Generic", 140, "Channels=5;Output=Digital;Use=Line follower;_label=5CH"),
            new("distance-sensors", "IR Obstacle Avoidance Module", "حساس تفادي عوائق IR", "Generic", 30, "Range=2-30cm;Output=Digital;Adjust=Trimmer;_label=IR"),
            new("distance-sensors", "TF-Luna LiDAR Range Sensor", "ليدار TF-Luna", "Generic", 1250, "Range=8m;Interface=UART, I2C;Rate=250Hz;_label=LUNA"),

            // ---------- Light ----------
            new("light-sensors", "BH1750 Light Intensity Sensor", "حساس شدة ضوء BH1750", "Generic", 75, "Range=1-65535 lx;Interface=I2C;Voltage=3-5V;_label=1750"),
            new("light-sensors", "LDR Photoresistor 5mm (10 pcs)", "مقاومة ضوئية LDR (10 قطع)", "Generic", 30, "Dark=1MΩ;Light=10-20kΩ;Size=5mm;_label=LDR"),
            new("light-sensors", "TCS34725 RGB Color Sensor", "حساس ألوان TCS34725", "Generic", 220, "Channels=RGB + clear;Interface=I2C;LED=Built-in;_label=TCS"),
            new("light-sensors", "TCS3200 Color Sensor", "حساس ألوان TCS3200", "Generic", 180, "Output=Frequency;LEDs=4 white;Voltage=5V;_label=3200"),
            new("light-sensors", "GUVA-S12SD UV Sensor", "حساس أشعة فوق بنفسجية", "Generic", 140, "Range=240-370nm;Output=Analog;Voltage=3-5V;_label=UV"),
            new("light-sensors", "APDS-9960 Gesture & Proximity", "حساس إيماءات APDS-9960", "Generic", 230, "Detects=Gesture, color, proximity;Interface=I2C;_label=9960"),
            new("light-sensors", "Flame Sensor Module", "حساس لهب", "Generic", 35, "Range=760-1100nm;Output=Analog + Digital;Angle=60°;_label=FLAME"),

            // ---------- Gas ----------
            new("gas-sensors", "MQ-2 Smoke & LPG Sensor", "حساس دخان وغاز MQ-2", "Generic", 80, "Detects=LPG, smoke, H2;Output=Analog + Digital;Heater=5V;_label=MQ-2", true),
            new("gas-sensors", "MQ-3 Alcohol Sensor", "حساس كحول MQ-3", "Generic", 85, "Detects=Alcohol vapor;Output=Analog + Digital;Heater=5V;_label=MQ-3"),
            new("gas-sensors", "MQ-4 Methane Sensor", "حساس ميثان MQ-4", "Generic", 85, "Detects=CH4, natural gas;Output=Analog + Digital;Heater=5V;_label=MQ-4"),
            new("gas-sensors", "MQ-7 Carbon Monoxide Sensor", "حساس أول أكسيد الكربون MQ-7", "Generic", 90, "Detects=CO;Output=Analog + Digital;Heater=5V;_label=MQ-7"),
            new("gas-sensors", "MQ-135 Air Quality Sensor", "حساس جودة هواء MQ-135", "Generic", 85, "Detects=NH3, CO2, benzene;Output=Analog + Digital;Heater=5V;_label=MQ135"),
            new("gas-sensors", "MH-Z19B NDIR CO2 Sensor", "حساس CO2 MH-Z19B", "Generic", 1150, "Range=0-5000ppm;Interface=UART, PWM;Type=NDIR;_label=CO2"),
            new("gas-sensors", "PMS5003 Particulate Matter Sensor", "حساس جزيئات غبار PMS5003", "Generic", 1250, "Measures=PM1, PM2.5, PM10;Interface=UART;_label=PM2.5"),
            new("gas-sensors", "SGP30 VOC & eCO2 Sensor", "حساس SGP30", "Sensirion", 520, "Measures=TVOC, eCO2;Interface=I2C;Voltage=3.3V;_label=SGP30"),

            // ---------- Electrical ----------
            new("electrical-sensors", "ACS712 Current Sensor 5A", "حساس تيار ACS712 5 أمبير", "Allegro", 90, "Range=±5A;Output=185mV/A;Isolation=Hall effect;_label=712"),
            new("electrical-sensors", "ACS712 Current Sensor 30A", "حساس تيار ACS712 30 أمبير", "Allegro", 110, "Range=±30A;Output=66mV/A;Isolation=Hall effect;_label=712"),
            new("electrical-sensors", "INA219 Current & Power Monitor", "حساس تيار وقدرة INA219", "Texas Instruments", 150, "Range=±3.2A, 26V;Interface=I2C;Resolution=12-bit;_label=INA"),
            new("electrical-sensors", "PZEM-004T AC Energy Meter", "عداد طاقة PZEM-004T", "Generic", 520, "Range=80-260V, 100A;Interface=UART;CT=Split core;_label=PZEM"),
            new("electrical-sensors", "Voltage Sensor Module 0-25V", "حساس جهد 0-25 فولت", "Generic", 30, "Range=0-25V DC;Output=Analog;Divider=5:1;_label=VOLT"),
            new("electrical-sensors", "HX711 Load Cell Amplifier", "مكبر حساس وزن HX711", "Generic", 70, "ADC=24-bit;Channels=2;Interface=Serial;_label=HX711"),
            new("electrical-sensors", "Load Cell 5kg", "حساس وزن 5 كيلو", "Generic", 120, "Capacity=5kg;Output=1mV/V;Wires=4;_label=5KG"),
            new("electrical-sensors", "TTP223 Capacitive Touch", "حساس لمس TTP223", "Generic", 20, "Type=Capacitive;Output=Digital;Voltage=2-5.5V;_label=TOUCH"),
            new("electrical-sensors", "FSR402 Force Sensitive Resistor", "حساس ضغط FSR402", "Generic", 210, "Range=0.2-20N;Diameter=12.7mm;Type=Resistive;_label=FSR"),
            new("electrical-sensors", "Sound Detection Module KY-038", "حساس صوت KY-038", "Generic", 35, "Mic=Electret;Output=Analog + Digital;Adjust=Trimmer;_label=SOUND"),
            new("electrical-sensors", "Heart Rate Sensor MAX30102", "حساس نبض وأكسجين MAX30102", "Generic", 170, "Measures=Heart rate, SpO2;Interface=I2C;Voltage=3.3V;_label=30102"),

            // ---------- Displays ----------
            new("lcd-displays", "LCD 16x2 with I2C Backpack (Blue)", "شاشة LCD 16x2 بموديول I2C", "Generic", 170, "Size=16x2;Interface=I2C;Backlight=Blue;_screen=lcd", true),
            new("lcd-displays", "LCD 16x2 (Green, Parallel)", "شاشة LCD 16x2 خضراء", "Generic", 110, "Size=16x2;Interface=Parallel;Backlight=Yellow-green;_screen=lcdg"),
            new("lcd-displays", "LCD 20x4 with I2C Backpack", "شاشة LCD 20x4 بموديول I2C", "Generic", 290, "Size=20x4;Interface=I2C;Backlight=Blue;_screen=lcd"),
            new("lcd-displays", "Nokia 5110 LCD 84x48", "شاشة نوكيا 5110", "Generic", 120, "Resolution=84x48;Interface=SPI;Backlight=Blue;_screen=lcdg"),
            new("lcd-displays", "12864 Graphic LCD (ST7920)", "شاشة جرافيك 12864", "Generic", 330, "Resolution=128x64;Interface=SPI, Parallel;Backlight=Blue;_screen=lcd"),
            new("oled-displays", "OLED 0.96in 128x64 I2C (White)", "شاشة OLED 0.96 بوصة", "Generic", 150, "Size=0.96in;Resolution=128x64;Interface=I2C;_screen=oled", true),
            new("oled-displays", "OLED 1.3in 128x64 SH1106", "شاشة OLED 1.3 بوصة", "Generic", 230, "Size=1.3in;Resolution=128x64;Interface=I2C;_screen=oled"),
            new("oled-displays", "OLED 0.91in 128x32 I2C", "شاشة OLED 0.91 بوصة", "Generic", 110, "Size=0.91in;Resolution=128x32;Interface=I2C;_screen=oled"),
            new("oled-displays", "OLED 1.5in RGB 128x128 SSD1351", "شاشة OLED ملونة 1.5 بوصة", "Waveshare", 780, "Size=1.5in;Colors=65K;Interface=SPI;_screen=tft"),
            new("tft-displays", "TFT 1.8in ST7735 128x160", "شاشة TFT 1.8 بوصة", "Generic", 210, "Size=1.8in;Resolution=128x160;Interface=SPI;_screen=tft"),
            new("tft-displays", "TFT 2.4in Touch Shield ILI9341", "شاشة TFT 2.4 بوصة لمس", "Generic", 420, "Size=2.4in;Touch=Resistive;Fits=Uno shield;_screen=tft", true),
            new("tft-displays", "TFT 3.5in Touch for Raspberry Pi", "شاشة 3.5 بوصة لمس لراسبيري", "Waveshare", 780, "Size=3.5in;Resolution=480x320;Touch=Resistive;_screen=tft"),
            new("tft-displays", "IPS 1.3in 240x240 ST7789", "شاشة IPS 1.3 بوصة", "Generic", 190, "Size=1.3in;Resolution=240x240;Interface=SPI;_screen=tft"),
            new("tft-displays", "Round TFT 1.28in GC9A01", "شاشة دائرية 1.28 بوصة", "Generic", 320, "Size=1.28in round;Resolution=240x240;Interface=SPI;_screen=round"),
            new("tft-displays", "E-Paper 2.9in Display", "شاشة حبر إلكتروني 2.9 بوصة", "Waveshare", 950, "Size=2.9in;Colors=Black/White;Interface=SPI;_screen=epaper"),
            new("tft-displays", "HDMI 7in Touch Display 1024x600", "شاشة 7 بوصة HDMI لمس", "Waveshare", 2900, "Size=7in;Resolution=1024x600;Touch=Capacitive;_screen=tft"),
            new("led-displays", "7-Segment Display 1-Digit (Red, CC)", "سفن سيجمنت رقم واحد", "Generic", 15, "Digits=1;Color=Red;Type=Common cathode;_screen=seg"),
            new("led-displays", "TM1637 4-Digit Clock Display", "شاشة TM1637 أربع أرقام", "Generic", 75, "Digits=4;Interface=2-wire;Color=Red;_screen=seg", true),
            new("led-displays", "MAX7219 8-Digit 7-Segment Module", "موديول MAX7219 ثمانية أرقام", "Generic", 140, "Digits=8;Interface=SPI;Color=Red;_screen=seg"),
            new("led-displays", "MAX7219 8x8 LED Matrix Module", "مصفوفة ليد 8x8 MAX7219", "Generic", 95, "Matrix=8x8;Interface=SPI;Chainable=Yes;_screen=matrix"),
            new("led-displays", "MAX7219 4-in-1 Dot Matrix", "مصفوفة ليد 4 في 1", "Generic", 260, "Matrix=32x8;Interface=SPI;Color=Red;_screen=matrix"),
            new("led-displays", "P10 Outdoor LED Panel (Red)", "شاشة P10 خارجي أحمر", "Generic", 450, "Pixels=32x16;Pitch=10mm;Use=Signs;_screen=matrix"),

            // ---------- Motors ----------
            new("dc-motors", "TT Gear Motor 1:48 with Wheel", "موتور TT بجيربوكس مع عجلة", "Generic", 65, "Voltage=3-6V;Speed=200 RPM;Ratio=1:48;_shape=gear", true),
            new("dc-motors", "N20 Micro Gear Motor 100RPM", "موتور N20 ميكرو", "Generic", 140, "Voltage=6V;Speed=100 RPM;Shaft=3mm D;_shape=gear"),
            new("dc-motors", "JGA25-370 Gear Motor with Encoder", "موتور JGA25-370 بإنكودر", "Generic", 420, "Voltage=12V;Speed=280 RPM;Encoder=Hall;_shape=gear"),
            new("dc-motors", "DC Motor 130 (3-6V)", "موتور DC 130", "Generic", 20, "Voltage=3-6V;Speed=10000 RPM;Shaft=2mm;_shape=can"),
            new("dc-motors", "RS-775 High Torque DC Motor", "موتور RS-775 عزم عالي", "Generic", 380, "Voltage=12-24V;Speed=12000 RPM;Power=150W;_shape=can"),
            new("dc-motors", "A2212 1000KV Brushless Motor", "موتور براشلس A2212", "Generic", 420, "KV=1000;Cells=2-3S LiPo;Use=Drones;_shape=bldc"),
            new("dc-motors", "30A ESC for Brushless Motors", "ESC 30 أمبير لموتور براشلس", "Generic", 380, "Current=30A;Cells=2-4S;BEC=5V 2A;_shape=esc"),
            new("dc-motors", "4WD Smart Robot Car Chassis Kit", "شاسيه عربية روبوت 4WD", "Generic", 650, "Motors=4x TT;Wheels=4;Platform=Acrylic;_shape=gear", true),
            new("servo-motors", "SG90 Micro Servo 9g", "سيرفو SG90", "Tower Pro", 55, "Torque=1.8kg·cm;Angle=180°;Voltage=4.8-6V", true, "Small, light servo for arms, pan-tilt and RC."),
            new("servo-motors", "MG90S Metal Gear Micro Servo", "سيرفو MG90S تروس معدن", "Tower Pro", 110, "Torque=2.2kg·cm;Gears=Metal;Angle=180°"),
            new("servo-motors", "MG996R High Torque Servo", "سيرفو MG996R عزم عالي", "Tower Pro", 230, "Torque=11kg·cm;Gears=Metal;Angle=180°", true),
            new("servo-motors", "DS3218 20kg Digital Servo", "سيرفو DS3218 ديجيتال", "Generic", 520, "Torque=20kg·cm;Angle=270°;Waterproof=Yes"),
            new("servo-motors", "SG90 360° Continuous Rotation Servo", "سيرفو SG90 دوران كامل", "Tower Pro", 70, "Rotation=360° continuous;Voltage=4.8-6V;Weight=9g"),
            new("servo-motors", "Pan-Tilt Bracket for SG90", "حامل Pan-Tilt لسيرفو SG90", "Generic", 60, "Axes=2;Fits=SG90, MG90S;Material=Plastic"),
            new("stepper-motors", "28BYJ-48 Stepper with ULN2003", "ستيبر 28BYJ-48 مع ULN2003", "Generic", 110, "Voltage=5V;Steps=2048 / rev;Driver=ULN2003 included;_shape=stepper", true),
            new("stepper-motors", "NEMA 17 Stepper 42x40mm", "ستيبر نيما 17", "Generic", 420, "Torque=0.4N·m;Step=1.8°;Current=1.5A;_shape=nema", true),
            new("stepper-motors", "NEMA 17 Pancake 42x23mm", "ستيبر نيما 17 رفيع", "Generic", 360, "Torque=0.13N·m;Step=1.8°;Use=Extruder;_shape=nema"),
            new("stepper-motors", "NEMA 23 Stepper 2.8N·m", "ستيبر نيما 23", "Generic", 1250, "Torque=2.8N·m;Step=1.8°;Current=4.2A;_shape=nema"),
            new("motor-drivers", "L298N Dual H-Bridge Driver", "درايفر L298N", "STMicroelectronics", 120, "Channels=2 DC / 1 stepper;Current=2A;Voltage=5-35V;_label=L298N", true),
            new("motor-drivers", "TB6612FNG Dual Motor Driver", "درايفر TB6612FNG", "Generic", 140, "Channels=2;Current=1.2A;Voltage=2.5-13.5V;_label=6612"),
            new("motor-drivers", "L9110S Dual Motor Driver", "درايفر L9110S", "Generic", 50, "Channels=2;Current=800mA;Voltage=2.5-12V;_label=9110"),
            new("motor-drivers", "BTS7960 43A H-Bridge", "درايفر BTS7960 43 أمبير", "Generic", 380, "Channels=1;Current=43A;Voltage=6-27V;_label=7960"),
            new("motor-drivers", "A4988 Stepper Driver", "درايفر ستيبر A4988", "Allegro", 75, "Current=2A;Microstep=1/16;Voltage=8-35V;_label=A4988"),
            new("motor-drivers", "DRV8825 Stepper Driver", "درايفر ستيبر DRV8825", "Texas Instruments", 110, "Current=2.2A;Microstep=1/32;Voltage=8.2-45V;_label=8825"),
            new("motor-drivers", "TMC2209 Silent Stepper Driver", "درايفر ستيبر TMC2209 صامت", "Trinamic", 260, "Current=2A;Microstep=1/256;Mode=StealthChop;_label=2209"),
            new("motor-drivers", "PCA9685 16-Channel Servo Driver", "درايفر سيرفو PCA9685 16 قناة", "NXP", 190, "Channels=16 PWM;Interface=I2C;Resolution=12-bit;_label=9685", true),
            new("motor-drivers", "CNC Shield V3 for Arduino", "شيلد CNC V3", "Generic", 160, "Axes=4;Drivers=A4988 / DRV8825;Fits=Uno;_label=CNC"),
            new("pumps-actuators", "Mini Submersible Water Pump 5V", "طلمبة مياه صغيرة 5 فولت", "Generic", 75, "Voltage=3-5V;Flow=120L/h;Hose=7.5mm;_shape=pump"),
            new("pumps-actuators", "12V Diaphragm Pump R385", "طلمبة 12 فولت R385", "Generic", 230, "Voltage=12V;Flow=2L/min;Self-priming=Yes;_shape=pump"),
            new("pumps-actuators", "12V Solenoid Water Valve", "صمام مياه سولينويد 12 فولت", "Generic", 210, "Voltage=12V;Thread=1/2in;Type=Normally closed;_shape=solenoid"),
            new("pumps-actuators", "Push-Pull Solenoid 12V", "سولينويد دفع وسحب 12 فولت", "Generic", 160, "Voltage=12V;Stroke=10mm;Force=5N;_shape=solenoid"),
            new("pumps-actuators", "Vibration Motor Coin 10mm", "موتور اهتزاز عملة", "Generic", 25, "Voltage=3V;Size=10x2.7mm;Speed=12000 RPM;_shape=coin"),
            new("pumps-actuators", "Cooling Fan 40mm 5V", "مروحة تبريد 40 مم 5 فولت", "Generic", 45, "Voltage=5V;Size=40x40x10mm;Connector=2-pin;_shape=fan"),
            new("pumps-actuators", "Cooling Fan 80mm 12V", "مروحة تبريد 80 مم 12 فولت", "Generic", 70, "Voltage=12V;Size=80x80x25mm;Airflow=30CFM;_shape=fan"),

            // ---------- Wireless ----------
            new("wifi-bluetooth", "HC-05 Bluetooth Module", "موديول بلوتوث HC-05", "Generic", 190, "Protocol=Bluetooth 2.0;Range=10m;Mode=Master / slave;_label=HC-05", true),
            new("wifi-bluetooth", "HC-06 Bluetooth Module", "موديول بلوتوث HC-06", "Generic", 170, "Protocol=Bluetooth 2.0;Range=10m;Mode=Slave;_label=HC-06"),
            new("wifi-bluetooth", "HM-10 BLE 4.0 Module", "موديول BLE HM-10", "Generic", 210, "Protocol=BLE 4.0;Chip=CC2541;Interface=UART;_label=HM-10"),
            new("wifi-bluetooth", "ESP32-WROOM-32E Module (bare)", "موديول ESP32-WROOM-32E", "Espressif", 210, "Chip=ESP32;Flash=4MB;Antenna=PCB;_label=WROOM"),
            new("wifi-bluetooth", "nRF52840 USB Dongle", "دونجل nRF52840", "Nordic", 650, "Protocol=BLE 5, Thread, Zigbee;Interface=USB;_label=52840"),
            new("rf-lora", "NRF24L01+ 2.4GHz Transceiver", "موديول NRF24L01", "Nordic", 70, "Frequency=2.4GHz;Range=100m;Interface=SPI;_label=NRF24", true),
            new("rf-lora", "NRF24L01+ PA/LNA with Antenna", "موديول NRF24L01 بهوائي", "Nordic", 190, "Frequency=2.4GHz;Range=1km;Interface=SPI;_label=PA+LNA"),
            new("rf-lora", "433MHz RF Transmitter & Receiver", "مرسل ومستقبل RF 433", "Generic", 45, "Frequency=433MHz;Range=100m;Modulation=ASK;_label=433"),
            new("rf-lora", "SX1278 LoRa Module Ra-02", "موديول لورا SX1278", "Semtech", 320, "Frequency=433MHz;Range=10km;Interface=SPI;_label=LORA", true),
            new("rf-lora", "RFM95W LoRa 868/915MHz", "موديول لورا RFM95W", "Semtech", 420, "Frequency=868/915MHz;Range=15km;Interface=SPI;_label=RFM95"),
            new("rf-lora", "RC522 RFID Reader with Cards", "قارئ RFID RC522 مع كروت", "NXP", 120, "Frequency=13.56MHz;Interface=SPI;Includes=Card + tag;_label=RC522", true),
            new("rf-lora", "PN532 NFC Module", "موديول NFC PN532", "NXP", 290, "Frequency=13.56MHz;Interface=I2C, SPI, UART;Mode=Read / write;_label=PN532"),
            new("rf-lora", "RFID Tags 13.56MHz (10 pcs)", "تاجات RFID (10 قطع)", "Generic", 80, "Frequency=13.56MHz;Type=MIFARE Classic 1K;Form=Keychain;_label=TAG"),
            new("rf-lora", "IR Receiver VS1838B + Remote", "مستقبل IR مع ريموت", "Vishay", 55, "Frequency=38kHz;Range=8m;Includes=Remote;_label=IR"),
            new("gsm-gps", "SIM800L GSM Module", "موديول GSM SIM800L", "SIMCom", 280, "Network=2G GSM;Features=SMS, calls, GPRS;Voltage=3.7-4.2V;_label=800L", true),
            new("gsm-gps", "SIM7600 4G LTE Module", "موديول 4G SIM7600", "SIMCom", 2400, "Network=4G LTE;GNSS=Yes;Interface=UART, USB;_label=7600"),
            new("gsm-gps", "NEO-6M GPS Module with Antenna", "موديول GPS NEO-6M", "u-blox", 260, "Channels=50;Accuracy=2.5m;Interface=UART;_label=NEO6M", true),
            new("gsm-gps", "NEO-M8N GPS with Compass", "موديول GPS NEO-M8N", "u-blox", 720, "GNSS=GPS, GLONASS;Compass=HMC5883;Interface=UART;_label=M8N"),
            new("interface-modules", "CP2102 USB to TTL Serial", "محول USB إلى TTL CP2102", "Generic", 110, "Chip=CP2102;Voltage=3.3V / 5V;Baud=Up to 1Mbps;_label=2102"),
            new("interface-modules", "CH340G USB to Serial", "محول USB إلى سيريال CH340", "Generic", 75, "Chip=CH340G;Voltage=3.3V / 5V;USB=Type-A;_label=CH340"),
            new("interface-modules", "FT232RL FTDI Adapter", "محول FTDI FT232RL", "Generic", 190, "Chip=FT232RL;Voltage=3.3V / 5V;USB=Mini-B;_label=FT232"),
            new("interface-modules", "4-Channel Logic Level Converter", "محول مستوى منطقي 4 قنوات", "Generic", 30, "Channels=4;Levels=3.3V ⇄ 5V;Type=Bi-directional;_label=LLC"),
            new("interface-modules", "MAX485 RS485 Module", "موديول RS485 MAX485", "Generic", 45, "Standard=RS485;Interface=UART;Speed=2.5Mbps;_label=485"),
            new("interface-modules", "MCP2515 CAN Bus Module", "موديول CAN MCP2515", "Microchip", 140, "Standard=CAN 2.0B;Interface=SPI;Transceiver=TJA1050;_label=2515"),
            new("interface-modules", "W5500 Ethernet Module", "موديول إيثرنت W5500", "Generic", 290, "Speed=10/100Mbps;Interface=SPI;Sockets=8;_label=W5500"),
            new("interface-modules", "MicroSD Card Module", "موديول ميكرو SD", "Generic", 40, "Cards=MicroSD;Interface=SPI;Voltage=3.3-5V;_label=SD"),
            new("interface-modules", "DS3231 Real-Time Clock", "موديول ساعة DS3231", "Generic", 120, "Accuracy=±2ppm;Interface=I2C;Battery=CR2032;_label=3231", true),
            new("interface-modules", "PCF8574 I2C GPIO Expander", "موسع منافذ PCF8574", "NXP", 60, "Pins=8;Interface=I2C;Addresses=8;_label=8574"),
            new("interface-modules", "TCA9548A I2C Multiplexer", "مالتي بلكسر I2C TCA9548A", "Texas Instruments", 110, "Channels=8;Interface=I2C;Voltage=1.6-5.5V;_label=9548"),

            // ---------- Power ----------
            new("voltage-regulators", "LM2596 Buck Converter 3A", "محول Buck LM2596", "Texas Instruments", 70, "Input=4-40V;Output=1.25-37V;Current=3A;_label=2596", true),
            new("voltage-regulators", "XL4015 Buck Converter 5A", "محول Buck XL4015", "Generic", 140, "Input=4-38V;Output=1.25-36V;Current=5A;_label=4015"),
            new("voltage-regulators", "MP1584 Mini Buck Converter", "محول Buck صغير MP1584", "Generic", 45, "Input=4.5-28V;Output=0.8-20V;Current=3A;_label=1584"),
            new("voltage-regulators", "XL6009 Boost Converter", "محول Boost XL6009", "Generic", 75, "Input=3-32V;Output=5-35V;Current=4A;_label=6009"),
            new("voltage-regulators", "MT3608 Mini Boost Converter", "محول Boost صغير MT3608", "Generic", 35, "Input=2-24V;Output=5-28V;Current=2A;_label=3608"),
            new("voltage-regulators", "AMS1117 3.3V Regulator Module", "منظم AMS1117 3.3 فولت", "Generic", 25, "Input=4.5-7V;Output=3.3V;Current=800mA;_label=1117"),
            new("voltage-regulators", "LM7805 5V Regulator (5 pcs)", "منظم LM7805 (5 قطع)", "STMicroelectronics", 40, "Output=5V;Current=1.5A;Package=TO-220;_label=7805"),
            new("voltage-regulators", "LM317 Adjustable Regulator (5 pcs)", "منظم LM317 (5 قطع)", "Texas Instruments", 45, "Output=1.25-37V;Current=1.5A;Package=TO-220;_label=LM317"),
            new("voltage-regulators", "Breadboard Power Supply MB102", "باور سبلاي للبريدبورد MB102", "Generic", 55, "Input=6.5-12V / USB;Output=3.3V + 5V;Current=700mA;_label=MB102", true),
            new("voltage-regulators", "Buck-Boost Converter XL6019 with Display", "محول Buck-Boost بشاشة", "Generic", 320, "Input=5-32V;Output=1.25-32V;Display=Voltage;_label=BB"),
            new("batteries", "18650 Li-ion Cell 2600mAh", "بطارية ليثيوم 18650", "Panasonic", 160, "Voltage=3.7V;Capacity=2600mAh;Discharge=5A;_bat=18650", true),
            new("batteries", "18650 Battery Holder 2-Cell", "حامل بطارية 18650 خليتين", "Generic", 30, "Cells=2x 18650;Output=7.4V;Leads=Wire;_bat=holder"),
            new("batteries", "LiPo Battery 3.7V 1000mAh", "بطارية ليبو 1000 مللي", "Generic", 210, "Voltage=3.7V;Capacity=1000mAh;Connector=JST-PH;_bat=lipo"),
            new("batteries", "LiPo 3S 2200mAh 30C", "بطارية ليبو 3S 2200", "Generic", 950, "Voltage=11.1V;Capacity=2200mAh;Discharge=30C;_bat=lipo"),
            new("batteries", "CR2032 Coin Cell (5 pcs)", "بطارية عملة CR2032 (5 قطع)", "Panasonic", 50, "Voltage=3V;Capacity=220mAh;Size=20mm;_bat=coin"),
            new("batteries", "9V Battery with Snap Connector", "بطارية 9 فولت مع كونكتور", "Generic", 45, "Voltage=9V;Type=Alkaline;Connector=Snap;_bat=9v"),
            new("batteries", "AA Battery Holder 4-Cell with Switch", "حامل 4 بطاريات AA بمفتاح", "Generic", 30, "Cells=4x AA;Output=6V;Switch=Yes;_bat=holder"),
            new("chargers-supplies", "TP4056 Li-ion Charger USB-C", "شاحن TP4056 تايب سي", "Generic", 25, "Input=5V USB-C;Charge=1A;Protection=Yes;_label=4056", true),
            new("chargers-supplies", "IP5306 Power Bank Module", "موديول باور بانك IP5306", "Generic", 75, "Input=5V;Output=5V 2.1A;Indicator=4 LEDs;_label=5306"),
            new("chargers-supplies", "3S BMS 20A Protection Board", "بورد حماية 3S BMS", "Generic", 120, "Cells=3S Li-ion;Current=20A;Balance=Yes;_label=BMS"),
            new("chargers-supplies", "12V 2A Power Adapter (5.5mm)", "أدابتر 12 فولت 2 أمبير", "Generic", 140, "Output=12V 2A;Plug=5.5x2.1mm;Input=100-240V;_label=12V"),
            new("chargers-supplies", "5V 3A Power Adapter (5.5mm)", "أدابتر 5 فولت 3 أمبير", "Generic", 130, "Output=5V 3A;Plug=5.5x2.1mm;Input=100-240V;_label=5V"),
            new("chargers-supplies", "12V 10A Switching Power Supply", "باور سبلاي 12 فولت 10 أمبير", "Generic", 520, "Output=12V 10A;Power=120W;Input=AC 220V;_label=120W"),
            new("chargers-supplies", "Solar Panel 6V 2W", "لوح طاقة شمسية 6 فولت", "Generic", 190, "Voltage=6V;Power=2W;Size=136x110mm;_label=SOLAR"),
            new("chargers-supplies", "DC Jack 5.5mm Female (5 pcs)", "جاك DC أنثى (5 قطع)", "Generic", 25, "Size=5.5x2.1mm;Mount=Panel;Rating=3A;_label=JACK"),

            // ---------- Potentiometers, inductors, crystals ----------
            new("inductors", "16MHz Crystal HC-49 (5 pcs)", "كريستال 16 ميجاهرتز (5 قطع)", "Generic", 30, "Frequency=16MHz;Package=HC-49S;Load=20pF;_cap=crystal"),
            new("inductors", "8MHz Crystal HC-49 (5 pcs)", "كريستال 8 ميجاهرتز (5 قطع)", "Generic", 30, "Frequency=8MHz;Package=HC-49S;Load=20pF;_cap=crystal"),
            new("inductors", "32.768kHz Watch Crystal (5 pcs)", "كريستال 32.768 كيلوهرتز (5 قطع)", "Generic", 25, "Frequency=32.768kHz;Package=Cylinder;Use=RTC;_cap=crystal"),
            new("inductors", "Inductor 10µH Radial (10 pcs)", "ملف 10 ميكروهنري (10 قطع)", "Generic", 30, "Inductance=10µH;Current=1A;Type=Radial;_cap=inductor"),
            new("inductors", "Inductor 100µH Radial (10 pcs)", "ملف 100 ميكروهنري (10 قطع)", "Generic", 35, "Inductance=100µH;Current=0.6A;Type=Radial;_cap=inductor"),
            new("inductors", "Toroid Inductor 47µH 3A (5 pcs)", "ملف تورويد 47 ميكروهنري", "Generic", 60, "Inductance=47µH;Current=3A;Use=Buck converters;_cap=toroid"),

            // ---------- ICs ----------
            new("integrated-circuits", "NE555 Timer IC (10 pcs)", "تايمر NE555 (10 قطع)", "Texas Instruments", 40, "Function=Timer;Package=DIP-8;Voltage=4.5-16V;_pins=8;_label=NE555", true),
            new("integrated-circuits", "LM358 Dual Op-Amp (10 pcs)", "مكبر عمليات LM358", "Texas Instruments", 35, "Function=Dual op-amp;Package=DIP-8;Supply=3-32V;_pins=8;_label=LM358"),
            new("integrated-circuits", "LM741 Op-Amp (5 pcs)", "مكبر عمليات LM741", "Texas Instruments", 30, "Function=Op-amp;Package=DIP-8;Supply=±5 to ±18V;_pins=8;_label=741"),
            new("integrated-circuits", "LM324 Quad Op-Amp (5 pcs)", "مكبر عمليات رباعي LM324", "Texas Instruments", 35, "Function=Quad op-amp;Package=DIP-14;Supply=3-32V;_pins=14;_label=LM324"),
            new("integrated-circuits", "74HC595 Shift Register (10 pcs)", "شيفت ريجستر 74HC595", "Nexperia", 45, "Function=8-bit shift register;Package=DIP-16;Voltage=2-6V;_pins=16;_label=HC595", true),
            new("integrated-circuits", "74HC165 Input Shift Register (5 pcs)", "شيفت ريجستر 74HC165", "Nexperia", 35, "Function=Parallel-in shift register;Package=DIP-16;_pins=16;_label=HC165"),
            new("integrated-circuits", "74HC00 Quad NAND (5 pcs)", "بوابات NAND 74HC00", "Nexperia", 25, "Function=4x NAND;Package=DIP-14;Voltage=2-6V;_pins=14;_label=HC00"),
            new("integrated-circuits", "74HC04 Hex Inverter (5 pcs)", "بوابات عكس 74HC04", "Nexperia", 25, "Function=6x NOT;Package=DIP-14;Voltage=2-6V;_pins=14;_label=HC04"),
            new("integrated-circuits", "74HC08 Quad AND (5 pcs)", "بوابات AND 74HC08", "Nexperia", 25, "Function=4x AND;Package=DIP-14;Voltage=2-6V;_pins=14;_label=HC08"),
            new("integrated-circuits", "74HC32 Quad OR (5 pcs)", "بوابات OR 74HC32", "Nexperia", 25, "Function=4x OR;Package=DIP-14;Voltage=2-6V;_pins=14;_label=HC32"),
            new("integrated-circuits", "CD4017 Decade Counter (5 pcs)", "عداد عشري CD4017", "Texas Instruments", 30, "Function=Decade counter;Package=DIP-16;Voltage=3-15V;_pins=16;_label=4017"),
            new("integrated-circuits", "ULN2003 Darlington Array (5 pcs)", "مصفوفة دارلنجتون ULN2003", "STMicroelectronics", 35, "Channels=7;Current=500mA;Package=DIP-16;_pins=16;_label=ULN"),
            new("integrated-circuits", "ATmega328P-PU with Bootloader", "متحكم ATmega328P ببوتلودر", "Microchip", 190, "Flash=32KB;Package=DIP-28;Bootloader=Arduino;_pins=28;_label=328P"),
            new("integrated-circuits", "ATtiny85-20PU", "متحكم ATtiny85", "Microchip", 95, "Flash=8KB;Package=DIP-8;Clock=20MHz;_pins=8;_label=T85"),
            new("integrated-circuits", "PIC16F877A Microcontroller", "متحكم PIC16F877A", "Microchip", 180, "Flash=14KB;Package=DIP-40;Clock=20MHz;_pins=40;_label=877A"),
            new("integrated-circuits", "PC817 Optocoupler (10 pcs)", "أوبتوكبلر PC817 (10 قطع)", "Generic", 30, "Isolation=5kV;Package=DIP-4;CTR=50-600%;_pins=4;_label=PC817"),
            new("integrated-circuits", "MAX232 RS232 Driver (2 pcs)", "دايفر MAX232", "Texas Instruments", 40, "Function=RS232 transceiver;Package=DIP-16;Voltage=5V;_pins=16;_label=MAX232"),
            new("integrated-circuits", "ADS1115 16-bit ADC Module", "موديول ADC ADS1115", "Texas Instruments", 160, "Resolution=16-bit;Channels=4;Interface=I2C;_pins=10;_label=1115"),
            new("integrated-circuits", "MCP4725 12-bit DAC Module", "موديول DAC MCP4725", "Microchip", 120, "Resolution=12-bit;Channels=1;Interface=I2C;_pins=6;_label=4725"),
            new("integrated-circuits", "PAM8403 Stereo Amplifier Module", "مكبر صوت PAM8403", "Generic", 35, "Output=2x 3W;Voltage=5V;Class=D;_pins=10;_label=8403"),
            new("integrated-circuits", "DFPlayer Mini MP3 Module", "موديول MP3 DFPlayer", "DFRobot", 120, "Storage=MicroSD;Output=3W speaker;Interface=UART;_pins=16;_label=MP3", true),

            // ---------- Addressable LEDs ----------
            new("addressable-leds", "WS2812B LED Strip 1m 60 LEDs", "شريط ليد WS2812B متر", "Worldsemi", 260, "LEDs=60 / m;Voltage=5V;Protocol=Single wire;_color=rainbow", true),
            new("addressable-leds", "WS2812B LED Strip 5m 30 LEDs/m", "شريط ليد WS2812B خمسة متر", "Worldsemi", 950, "LEDs=150;Voltage=5V;IP=IP30;_color=rainbow"),
            new("addressable-leds", "WS2812B Ring 16 LEDs", "حلقة ليد WS2812B 16", "Worldsemi", 110, "LEDs=16;Diameter=44mm;Voltage=5V;_color=ring"),
            new("addressable-leds", "WS2812B 8x8 Matrix Panel", "مصفوفة ليد WS2812B 8x8", "Worldsemi", 320, "LEDs=64;Size=65x65mm;Voltage=5V;_color=rainbow"),
            new("addressable-leds", "RGB LED Module KY-016", "موديول ليد RGB", "Generic", 25, "Type=Common cathode;Pins=4;Voltage=5V;_color=rgb"),
            new("addressable-leds", "12V LED Strip 5m Warm White", "شريط ليد 12 فولت أبيض دافئ", "Generic", 280, "Length=5m;Color=Warm white;Voltage=12V;_color=warm"),
            new("addressable-leds", "1W High-Power LED Star (5 pcs)", "ليد باور 1 وات (5 قطع)", "Generic", 60, "Power=1W;Color=Cool white;Heat sink=Star PCB;_color=white"),
            new("addressable-leds", "Laser Diode Module 5V Red", "موديول ليزر أحمر", "Generic", 35, "Wavelength=650nm;Power=5mW;Voltage=5V;_color=laser"),

            // ---------- Breadboards etc ----------
            new("breadboards", "Breadboard 830 Points", "بريدبورد 830 نقطة", "Generic", 75, "Points=830;Size=165x55mm;Rails=4;_bb=full", true),
            new("breadboards", "Breadboard 400 Points", "بريدبورد 400 نقطة", "Generic", 45, "Points=400;Size=83x55mm;Rails=2;_bb=half"),
            new("breadboards", "Mini Breadboard 170 Points (Color)", "بريدبورد ميني 170 نقطة", "Generic", 20, "Points=170;Size=45x35mm;Colors=Assorted;_bb=mini"),
            new("breadboards", "Perfboard 7x9cm Double-Sided (5 pcs)", "بورد مثقب 7x9 (5 قطع)", "Generic", 60, "Size=7x9cm;Sides=Double;Pitch=2.54mm;_bb=perf"),
            new("breadboards", "Perfboard Kit 4 Sizes (8 pcs)", "طقم بوردات مثقبة 4 مقاسات", "Generic", 95, "Sizes=2x8, 3x7, 4x6, 5x7cm;Sides=Double;Pitch=2.54mm;_bb=perf"),
            new("breadboards", "Stripboard 10x24cm", "بورد شرائح 10x24", "Generic", 70, "Size=10x24cm;Type=Copper strips;Pitch=2.54mm;_bb=perf"),
            new("jumper-wires", "Jumper Wires M-M 40 pcs 20cm", "أسلاك جمبر ذكر-ذكر 40", "Generic", 40, "Type=Male-male;Length=20cm;Count=40;_wire=mm", true),
            new("jumper-wires", "Jumper Wires M-F 40 pcs 20cm", "أسلاك جمبر ذكر-أنثى 40", "Generic", 40, "Type=Male-female;Length=20cm;Count=40;_wire=mf"),
            new("jumper-wires", "Jumper Wires F-F 40 pcs 20cm", "أسلاك جمبر أنثى-أنثى 40", "Generic", 40, "Type=Female-female;Length=20cm;Count=40;_wire=ff"),
            new("jumper-wires", "Breadboard Jumper Kit 140 pcs", "طقم أسلاك بريدبورد 140", "Generic", 65, "Count=140;Lengths=14;Type=Pre-bent;_wire=kit"),
            new("jumper-wires", "Hookup Wire 22AWG 6 Colors", "سلك توصيل 22AWG ست ألوان", "Generic", 180, "Gauge=22AWG;Length=6x 10m;Core=Solid;_wire=spool"),
            new("jumper-wires", "Silicone Wire 18AWG 10m", "سلك سيليكون 18AWG", "Generic", 140, "Gauge=18AWG;Length=10m;Temp=200°C;_wire=spool"),
            new("jumper-wires", "USB-C Cable 1m", "كابل تايب سي متر", "Generic", 60, "Type=USB-A to C;Length=1m;Data=Yes;_wire=usb"),
            new("jumper-wires", "Micro-USB Data Cable 1m", "كابل مايكرو يو إس بي", "Generic", 45, "Type=USB-A to Micro-B;Length=1m;Data=Yes;_wire=usb"),
            new("jumper-wires", "USB-B Cable for Arduino 1.5m", "كابل أردوينو USB-B", "Generic", 50, "Type=USB-A to B;Length=1.5m;Fits=Uno, Mega;_wire=usb"),
            new("jumper-wires", "Heat Shrink Tubing Kit 328 pcs", "طقم انكماش حراري 328 قطعة", "Generic", 85, "Pieces=328;Sizes=8;Ratio=2:1;_wire=shrink"),
            new("headers-terminals", "Male Pin Header 1x40 (10 pcs)", "هيدر ذكر 1x40 (10 قطع)", "Generic", 35, "Pins=40;Pitch=2.54mm;Rows=1;_hdr=male"),
            new("headers-terminals", "Female Pin Header 1x40 (10 pcs)", "هيدر أنثى 1x40 (10 قطع)", "Generic", 45, "Pins=40;Pitch=2.54mm;Rows=1;_hdr=female"),
            new("headers-terminals", "Screw Terminal 2-Pin 5mm (10 pcs)", "تيرمنال مسمار 2 طرف (10 قطع)", "Generic", 30, "Positions=2;Pitch=5mm;Rating=10A;_hdr=terminal"),
            new("headers-terminals", "Screw Terminal 3-Pin 5mm (10 pcs)", "تيرمنال مسمار 3 أطراف (10 قطع)", "Generic", 40, "Positions=3;Pitch=5mm;Rating=10A;_hdr=terminal"),
            new("headers-terminals", "JST-XH Connector Kit 230 pcs", "طقم كونكتور JST-XH", "Generic", 140, "Pieces=230;Pitch=2.54mm;Sizes=2-5 pin;_hdr=jst"),
            new("headers-terminals", "Dupont Connector Kit 620 pcs", "طقم كونكتور دوبونت 620", "Generic", 120, "Pieces=620;Pitch=2.54mm;Housings=1-10 pin;_hdr=jst"),
            new("headers-terminals", "XT60 Connector Pair (5 pairs)", "كونكتور XT60 (5 أزواج)", "Generic", 75, "Rating=60A;Use=Batteries;Gender=Male + female;_hdr=xt60"),
            new("headers-terminals", "IC Socket DIP-8 (10 pcs)", "سوكيت IC 8 أرجل (10 قطع)", "Generic", 20, "Pins=8;Pitch=2.54mm;Type=Dual wipe;_hdr=socket"),
            new("headers-terminals", "IC Socket DIP-28 (5 pcs)", "سوكيت IC 28 رجل (5 قطع)", "Generic", 30, "Pins=28;Pitch=2.54mm;Type=Dual wipe;_hdr=socket"),

            // ---------- Switches & Relays ----------
            new("buttons-switches", "Tactile Push Button 6x6mm (20 pcs)", "زرار تاكتايل 6x6 (20 قطعة)", "Generic", 30, "Size=6x6x5mm;Pins=4;Type=Momentary;_sw=tact", true),
            new("buttons-switches", "Tactile Button 12x12 with Caps (10 pcs)", "زرار 12x12 بأغطية (10 قطع)", "Generic", 50, "Size=12x12mm;Caps=5 colors;Type=Momentary;_sw=tact"),
            new("buttons-switches", "Arcade Button 30mm (Red)", "زرار أركيد 30 مم", "Generic", 45, "Diameter=30mm;Switch=Microswitch;Color=Red;_sw=arcade"),
            new("buttons-switches", "Toggle Switch SPDT (5 pcs)", "مفتاح تبديل SPDT (5 قطع)", "Generic", 50, "Type=SPDT;Rating=6A 125V;Mount=Panel;_sw=toggle"),
            new("buttons-switches", "Rocker Switch KCD1 (5 pcs)", "مفتاح روكر KCD1 (5 قطع)", "Generic", 35, "Type=SPST;Rating=6A 250V;Size=21x15mm;_sw=rocker"),
            new("buttons-switches", "Slide Switch SS12D00 (10 pcs)", "مفتاح سلايد (10 قطع)", "Generic", 25, "Type=SPDT;Pitch=2.54mm;Rating=0.5A;_sw=slide"),
            new("buttons-switches", "4x4 Membrane Keypad", "كيباد 4x4 غشائي", "Generic", 45, "Keys=16;Interface=8-pin matrix;Adhesive=Yes;_sw=keypad", true),
            new("buttons-switches", "Joystick Module KY-023", "موديول جويستيك", "Generic", 45, "Axes=2 analog;Button=Yes;Voltage=5V;_sw=joystick"),
            new("buttons-switches", "Limit Switch with Lever (5 pcs)", "ليمت سويتش برافعة (5 قطع)", "Generic", 45, "Type=SPDT;Rating=5A;Lever=Roller;_sw=limit"),
            new("buttons-switches", "Reed Switch Magnetic (5 pcs)", "ريد سويتش مغناطيسي (5 قطع)", "Generic", 35, "Type=Normally open;Length=14mm;Glass=Yes;_sw=reed"),
            new("relays", "1-Channel Relay Module 5V", "موديول ريليه قناة واحدة", "Songle", 45, "Channels=1;Coil=5V;Contacts=10A 250VAC;_relay=1", true),
            new("relays", "2-Channel Relay Module 5V", "موديول ريليه قناتين", "Songle", 75, "Channels=2;Coil=5V;Optocoupler=Yes;_relay=2"),
            new("relays", "4-Channel Relay Module 5V", "موديول ريليه 4 قنوات", "Songle", 130, "Channels=4;Coil=5V;Optocoupler=Yes;_relay=4"),
            new("relays", "8-Channel Relay Module 5V", "موديول ريليه 8 قنوات", "Songle", 240, "Channels=8;Coil=5V;Optocoupler=Yes;_relay=8"),
            new("relays", "1-Channel Relay Module 12V", "موديول ريليه 12 فولت", "Songle", 50, "Channels=1;Coil=12V;Contacts=10A 250VAC;_relay=1"),
            new("relays", "Solid State Relay SSR-40DA", "ريليه صلبة SSR-40DA", "Generic", 230, "Load=40A 380VAC;Control=3-32VDC;Type=Zero-cross;_relay=ssr"),
            new("relays", "Relay SRD-05VDC (5 pcs)", "ريليه SRD-05VDC (5 قطع)", "Songle", 60, "Coil=5V;Contacts=10A 250VAC;Type=SPDT;_relay=bare"),

            // ---------- Tools ----------
            new("soldering", "Soldering Iron 60W Adjustable", "كاوية لحام 60 وات", "Generic", 280, "Power=60W;Temperature=200-450°C;Tip=900M;_tool=iron", true),
            new("soldering", "Pinecil V2 Smart Soldering Iron", "كاوية Pinecil V2", "Pinecil", 1450, "Power=Up to 88W;Input=USB-C PD;Heat-up=12s;_tool=iron", true),
            new("soldering", "Soldering Station 936D", "محطة لحام 936D", "Generic", 950, "Power=60W;Temperature=200-480°C;Display=Digital;_tool=station"),
            new("soldering", "Hot Air Rework Station 858D", "محطة هوت إير 858D", "Generic", 1650, "Power=700W;Temperature=100-500°C;Airflow=Adjustable;_tool=station"),
            new("soldering", "Solder Wire 0.8mm 100g (63/37)", "سلك قصدير 0.8 مم", "Generic", 160, "Alloy=Sn63/Pb37;Diameter=0.8mm;Flux=Rosin core;_tool=solder"),
            new("soldering", "Solder Wire Lead-Free 0.6mm 50g", "سلك قصدير بدون رصاص", "Generic", 190, "Alloy=SAC305;Diameter=0.6mm;Flux=No-clean;_tool=solder"),
            new("soldering", "Flux Paste 50g", "معجون فلكس", "Generic", 70, "Type=Rosin;Weight=50g;Clean=No-clean;_tool=flux"),
            new("soldering", "Desoldering Pump", "شفاط قصدير", "Generic", 60, "Body=Aluminum;Tip=Heat-resistant;Length=19cm;_tool=pump"),
            new("soldering", "Desoldering Wick 2mm", "شريط إزالة قصدير", "Generic", 35, "Width=2mm;Length=1.5m;Flux=Yes;_tool=solder"),
            new("soldering", "Helping Hands with Magnifier", "ماسك لحام بعدسة", "Generic", 180, "Arms=2 clips;Magnifier=3x;Base=Cast iron;_tool=hands"),
            new("soldering", "Soldering Iron Tips 900M (10 pcs)", "سنون كاوية 900M (10 قطع)", "Generic", 120, "Shapes=10;Fits=936, 60W irons;Plating=Iron;_tool=iron"),
            new("measuring", "Digital Multimeter DT-830B", "ملتيميتر DT-830B", "Generic", 160, "DC V=1000V;Current=10A;Display=3½ digit;_tool=meter"),
            new("measuring", "UNI-T UT33D+ Multimeter", "ملتيميتر UNI-T UT33D+", "Uni-T", 720, "Range=Auto;True RMS=No;NCV=Yes;_tool=meter", true),
            new("measuring", "UNI-T UT61E+ True RMS Multimeter", "ملتيميتر UNI-T UT61E+", "Uni-T", 2600, "Counts=22000;True RMS=Yes;Interface=USB;_tool=meter"),
            new("measuring", "Hantek 2D72 Handheld Oscilloscope", "أوسيلوسكوب Hantek 2D72", "Hantek", 6900, "Bandwidth=70MHz;Channels=2 + AWG;Sample=250MSa/s;_tool=scope", true),
            new("measuring", "DSO138 Oscilloscope Kit", "كيت أوسيلوسكوب DSO138", "Generic", 750, "Bandwidth=200kHz;Display=2.4in TFT;Build=DIY kit;_tool=scope"),
            new("measuring", "USB Logic Analyzer 24MHz 8CH", "لوجيك أنالايزر 8 قنوات", "Generic", 280, "Channels=8;Sample=24MHz;Software=Sigrok;_tool=analyzer"),
            new("measuring", "USB Tester Voltage/Current Meter", "تستر USB جهد وتيار", "Generic", 140, "Range=3-20V, 0-3A;Display=Color LCD;QC=Yes;_tool=meter"),
            new("measuring", "LCR-T4 Component Tester", "تستر مكونات LCR-T4", "Generic", 260, "Tests=R, C, L, diodes, transistors;Display=LCD;_tool=meter"),
            new("measuring", "Bench Power Supply 30V 5A", "باور سبلاي معمل 30 فولت 5 أمبير", "Generic", 3200, "Output=0-30V, 0-5A;Display=4-digit;Protection=OVP, OCP;_tool=psu", true),
            new("hand-tools", "Wire Stripper Automatic", "قشارة سلك أوتوماتيك", "Generic", 230, "Range=10-24AWG;Cutter=Yes;Self-adjusting=Yes;_tool=stripper"),
            new("hand-tools", "Flush Cutter 170II", "قصافة 170", "Generic", 75, "Length=125mm;Cut=Up to 1.3mm copper;Spring=Yes;_tool=cutter"),
            new("hand-tools", "ESD Tweezers Set (6 pcs)", "طقم ملاقط ESD", "Generic", 120, "Pieces=6;Material=Stainless;Anti-static=Yes;_tool=tweezers"),
            new("hand-tools", "Precision Screwdriver Set 25-in-1", "طقم مفكات دقيقة 25 قطعة", "Generic", 210, "Bits=24;Handle=Magnetic;Case=Yes;_tool=screwdriver"),
            new("hand-tools", "Crimping Tool for Dupont/JST", "زرادية كبس دوبونت", "Generic", 390, "Fits=Dupont, JST-XH;Range=0.1-1mm²;Ratchet=Yes;_tool=crimper"),
            new("hand-tools", "Hot Glue Gun 20W with Sticks", "مسدس شمع 20 وات", "Generic", 120, "Power=20W;Sticks=7mm x 10;Heat-up=3min;_tool=glue"),
            new("hand-tools", "Silicone Soldering Mat 45x30cm", "مفرش لحام سيليكون", "Generic", 230, "Size=45x30cm;Heat=500°C;Magnetic=Screw slots;_tool=mat"),
            new("hand-tools", "Component Storage Box 24 Compartments", "علبة تخزين مكونات 24 خانة", "Generic", 110, "Compartments=24;Dividers=Removable;Material=PP;_tool=box"),
        };

        // ---------- generated families ----------

        private static readonly string[] ResistorValues =
            { "1Ω","4.7Ω","10Ω","22Ω","47Ω","68Ω","100Ω","150Ω","220Ω","330Ω","470Ω","680Ω","1kΩ","1.5kΩ","2.2kΩ","3.3kΩ","4.7kΩ","6.8kΩ","10kΩ","15kΩ","22kΩ","33kΩ","47kΩ","68kΩ","100kΩ","220kΩ","470kΩ","1MΩ" };

        private static IEnumerable<Item> Generated()
        {
            foreach (var v in ResistorValues)
            {
                var featured = v is "220Ω" or "10kΩ";
                yield return new("resistors", $"Resistor {v} 1/4W (10 pcs)", $"مقاومة {v} ربع وات (10 قطع)", "Yageo", v.Contains('M') || v.StartsWith("1Ω") ? 8 : 6,
                    $"Resistance={v};Power=0.25W;Tolerance=±1%", featured);
            }
            yield return new("resistors", "Resistor Kit 30 Values (600 pcs)", "طقم مقاومات 30 قيمة (600 قطعة)", "Yageo", 180, "Values=30;Pieces=600;Power=0.25W;Resistance=4.7kΩ", true);
            yield return new("resistors", "Resistor 0.1Ω 5W Cement (5 pcs)", "مقاومة أسمنت 0.1 أوم 5 وات", "Generic", 40, "Resistance=0.1Ω;Power=5W;Type=Cement;_res=cement");
            yield return new("resistors", "Resistor 10Ω 5W Cement (5 pcs)", "مقاومة أسمنت 10 أوم 5 وات", "Generic", 40, "Resistance=10Ω;Power=5W;Type=Cement;_res=cement");
            yield return new("resistors", "Resistor Network 10kΩ 9-pin (5 pcs)", "شبكة مقاومات 10 كيلو", "Generic", 30, "Resistance=10kΩ;Pins=9;Type=SIP bussed;_res=sip");

            foreach (var (v, price) in new[] { ("10pF", 6m), ("22pF", 6m), ("100pF", 6m), ("1nF", 6m), ("10nF", 6m), ("100nF", 7m), ("1µF", 10m) })
                yield return new("capacitors", $"Ceramic Capacitor {v} 50V (10 pcs)", $"مكثف سيراميك {v} (10 قطع)", "Generic", price,
                    $"Capacitance={v};Voltage=50V;Dielectric=Ceramic;_cap=ceramic", v == "100nF");

            foreach (var (v, volt, price) in new[] { ("1µF","50V",10m), ("4.7µF","50V",10m), ("10µF","25V",10m), ("47µF","25V",12m), ("100µF","25V",14m), ("220µF","16V",16m), ("470µF","16V",20m), ("1000µF","16V",28m), ("1000µF","35V",40m), ("2200µF","25V",55m), ("4700µF","25V",85m) })
                yield return new("capacitors", $"Electrolytic Capacitor {v} {volt} (10 pcs)", $"مكثف إلكتروليتي {v} {volt} (10 قطع)", "Panasonic", price,
                    $"Capacitance={v};Voltage={volt};Temp=105°C;_cap=electrolytic", v == "100µF");

            yield return new("capacitors", "Ceramic Capacitor Kit 30 Values (300 pcs)", "طقم مكثفات سيراميك (300 قطعة)", "Generic", 110, "Values=30;Range=2pF-100nF;Pieces=300;_cap=ceramic");
            yield return new("capacitors", "Electrolytic Capacitor Kit 12 Values (120 pcs)", "طقم مكثفات إلكتروليتية (120 قطعة)", "Generic", 160, "Values=12;Range=1-470µF;Pieces=120;_cap=electrolytic", true);
            yield return new("capacitors", "Supercapacitor 5.5V 1F", "سوبر كاباسيتور 5.5 فولت 1 فاراد", "Panasonic", 60, "Capacitance=1F;Voltage=5.5V;Type=Coin;_cap=super");
            yield return new("capacitors", "Film Capacitor 100nF 400V (5 pcs)", "مكثف فيلم 100 نانو 400 فولت", "Generic", 30, "Capacitance=100nF;Voltage=400V;Type=Polyester;_cap=film");

            foreach (var v in new[] { "1kΩ", "5kΩ", "10kΩ", "50kΩ", "100kΩ" })
                yield return new("potentiometers", $"Rotary Potentiometer {v} B-Taper", $"مقاومة متغيرة {v}", "Generic", 18,
                    $"Resistance={v};Taper=Linear B;Shaft=6mm;_pot=rotary", v == "10kΩ");
            foreach (var v in new[] { "1kΩ", "10kΩ", "100kΩ" })
                yield return new("potentiometers", $"Trimmer Potentiometer {v} 3296W (5 pcs)", $"تريمر {v} (5 قطع)", "Generic", 35,
                    $"Resistance={v};Turns=25;Type=3296W;_pot=trimmer");
            yield return new("potentiometers", "Slide Potentiometer 10kΩ 60mm", "مقاومة منزلقة 10 كيلو", "Generic", 55, "Resistance=10kΩ;Travel=60mm;Taper=Linear;_pot=slide");
            yield return new("potentiometers", "Potentiometer Knobs (10 pcs)", "أزرار مقاومات متغيرة (10 قطع)", "Generic", 30, "Fits=6mm D-shaft;Diameter=15mm;Colors=Assorted;_pot=knob");

            var ledColors = new (string En, string Ar, string Hex)[]
            {
                ("Red","أحمر","#E5383B"), ("Green","أخضر","#2BB673"), ("Blue","أزرق","#2F6BFF"), ("Yellow","أصفر","#F2C230"),
                ("White","أبيض","#F4F7FF"), ("Orange","برتقالي","#F38B2A"), ("Warm White","أبيض دافئ","#FFD9A0"), ("UV","بنفسجي","#8B5CF6")
            };
            foreach (var c in ledColors)
                yield return new("indicator-leds", $"LED 5mm {c.En} (20 pcs)", $"ليد 5 مم {c.Ar} (20 قطعة)", "Generic", 20,
                    $"Color={c.En};Size=5mm;Forward=2-3.2V;_color={c.Hex}", c.En == "Red");
            foreach (var c in ledColors.Take(5))
                yield return new("indicator-leds", $"LED 3mm {c.En} (20 pcs)", $"ليد 3 مم {c.Ar} (20 قطعة)", "Generic", 18,
                    $"Color={c.En};Size=3mm;Forward=2-3.2V;_color={c.Hex}");
            yield return new("indicator-leds", "LED 5mm RGB Common Cathode (10 pcs)", "ليد RGB 5 مم (10 قطع)", "Generic", 35, "Color=RGB;Size=5mm;Pins=4;_color=rgb", true);
            yield return new("indicator-leds", "LED 10mm Red (10 pcs)", "ليد 10 مم أحمر (10 قطع)", "Generic", 30, "Color=Red;Size=10mm;Forward=2V;_color=#E5383B");
            yield return new("indicator-leds", "LED Assortment Kit 5 Colors (100 pcs)", "طقم ليدات 5 ألوان (100 قطعة)", "Generic", 75, "Colors=5;Sizes=3mm + 5mm;Pieces=100;_color=rgb", true);
            yield return new("indicator-leds", "Bar Graph LED 10-Segment", "ليد بار 10 خانات", "Generic", 35, "Segments=10;Color=Red;Package=DIP-20;_color=#E5383B");

            var transistors = new (string Part, string Kind, string Rating, decimal Price, string Pkg)[]
            {
                ("2N2222","NPN BJT","40V 600mA",20,"TO-92"), ("2N3904","NPN BJT","40V 200mA",18,"TO-92"), ("2N3906","PNP BJT","40V 200mA",18,"TO-92"),
                ("BC547","NPN BJT","45V 100mA",15,"TO-92"), ("BC557","PNP BJT","45V 100mA",15,"TO-92"), ("S8050","NPN BJT","25V 1.5A",15,"TO-92"),
                ("TIP120","NPN Darlington","60V 5A",45,"TO-220"), ("TIP122","NPN Darlington","100V 5A",50,"TO-220"), ("TIP31C","NPN BJT","100V 3A",40,"TO-220"),
                ("IRF540N","N-MOSFET","100V 33A",90,"TO-220"), ("IRFZ44N","N-MOSFET","55V 49A",80,"TO-220"), ("IRLZ44N","Logic-level N-MOSFET","55V 47A",95,"TO-220"),
                ("IRF9540","P-MOSFET","100V 19A",110,"TO-220"), ("2N7000","N-MOSFET","60V 200mA",25,"TO-92"), ("BS170","N-MOSFET","60V 500mA",25,"TO-92")
            };
            foreach (var t in transistors)
                yield return new("transistors", $"{t.Part} {t.Kind} (10 pcs)", $"ترانزستور {t.Part} (10 قطع)", t.Pkg == "TO-220" ? "onsemi" : "Nexperia", t.Price,
                    $"Type={t.Kind};Rating={t.Rating};Package={t.Pkg};_label={t.Part};_pkg={t.Pkg}", t.Part is "2N2222" or "IRFZ44N");
            yield return new("transistors", "Transistor Assortment 24 Types (480 pcs)", "طقم ترانزستورات 24 نوع", "Generic", 220, "Types=24;Pieces=480;Package=TO-92;_label=KIT;_pkg=TO-92");

            var diodes = new (string Part, string Kind, string Rating, decimal Price)[]
            {
                ("1N4007","Rectifier","1000V 1A",15), ("1N4001","Rectifier","50V 1A",15), ("1N4148","Signal","100V 200mA",12),
                ("1N5819","Schottky","40V 1A",20), ("1N5822","Schottky","40V 3A",30), ("SR560","Schottky","60V 5A",40),
                ("1N4733A","Zener 5.1V","1W",20), ("1N4742A","Zener 12V","1W",20), ("1N4728A","Zener 3.3V","1W",20)
            };
            foreach (var d in diodes)
                yield return new("diodes", $"{d.Part} {d.Kind} Diode (10 pcs)", $"ديود {d.Part} (10 قطع)", "Vishay", d.Price,
                    $"Type={d.Kind};Rating={d.Rating};Package=DO-41;_label={d.Part}", d.Part == "1N4007");
            yield return new("diodes", "KBPC5010 Bridge Rectifier 50A", "قنطرة توحيد 50 أمبير", "Generic", 75, "Type=Bridge;Rating=1000V 50A;Package=Square;_label=BRIDGE");
            yield return new("diodes", "DB107 Bridge Rectifier 1A (5 pcs)", "قنطرة توحيد DB107 (5 قطع)", "Generic", 25, "Type=Bridge;Rating=1000V 1A;Package=DIP-4;_label=DB107");
        }

        // Opening offers: the "was" price for a few popular parts (the price itself stays as listed)
        public static readonly Dictionary<string, decimal> LaunchDeals = new()
        {
            ["arduino-starter-kit-uno-200-parts"] = 1750m,
            ["arduino-uno-r3"] = 780m,
            ["esp32-devkit-v1"] = 420m,
            ["raspberry-pi-pico"] = 330m,
            ["4wd-smart-robot-car-chassis-kit"] = 850m,
            ["sg90-micro-servo-9g"] = 70m,
            ["hc-sr04-ultrasonic-sensor"] = 75m,
            ["oled-0-96in-128x64-i2c-white"] = 190m,
            ["uni-t-ut33d-multimeter"] = 890m,
            ["pinecil-v2-smart-soldering-iron"] = 1750m,
            ["breadboard-830-points"] = 95m,
            ["dht22-temperature-humidity"] = 230m,
        };

        public static async Task SeedAsync(AppDbContext db)
        {
            // 1. Categories (parents first, matched by slug)
            var existing = await db.Categories.ToDictionaryAsync(c => c.Slug);
            foreach (var c in Categories.OrderBy(c => c.Parent == null ? 0 : 1))
            {
                if (!existing.TryGetValue(c.Slug, out var cat))
                {
                    cat = new Category { Slug = c.Slug };
                    db.Categories.Add(cat);
                    existing[c.Slug] = cat;
                }
                cat.NameEn = c.En;
                cat.NameAr = c.Ar;
                cat.Glyph = c.Glyph;
                cat.Designator = c.Designator;
                cat.SortOrder = c.Sort;
                cat.ParentCategory = c.Parent == null ? null : existing[c.Parent];
            }
            await db.SaveChangesAsync();

            // 2. Brands
            var brands = await db.Brands.ToDictionaryAsync(b => b.Name);
            foreach (var name in Brands.Where(n => !brands.ContainsKey(n)))
            {
                var b = new Brand { Name = name };
                db.Brands.Add(b);
                brands[name] = b;
            }
            await db.SaveChangesAsync();

            // 3. Products, matched by SKU
            var skus = (await db.Products.Select(p => p.Sku).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var slugs = (await db.Products.Select(p => p.Slug).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var blurbs = Categories.ToDictionary(c => c.Slug);
            var added = 0;
            var created = DateTime.UtcNow.AddDays(-120);

            foreach (var item in HandPicked().Concat(Generated()))
            {
                var slug = Slugify(item.En);
                var sku = "HH-" + slug.ToUpperInvariant();
                if (sku.Length > 50) sku = sku[..50];
                if (skus.Contains(sku) || slugs.Contains(slug)) continue;

                var hash = StableHash(sku);
                var cat = blurbs[item.Cat];
                var specs = ParseSpecs(item.Specs);

                db.Products.Add(new Product
                {
                    NameEn = item.En,
                    NameAr = item.Ar,
                    Slug = slug,
                    Sku = sku,
                    DescriptionEn = item.Desc ?? $"{item.En}. {cat.BlurbEn}",
                    DescriptionAr = $"{item.Ar}. {cat.BlurbAr}",
                    Price = item.Price,
                    OldPrice = LaunchDeals.TryGetValue(slug, out var was) ? was : null,
                    // Deterministic stock: about 1 in 25 out of stock, some low
                    StockQuantity = hash % 25 == 0 ? 0 : hash % 7 == 0 ? 3 + (int)(hash % 3) : 15 + (int)(hash % 140),
                    LowStockThreshold = 5,
                    IsFeatured = item.Featured,
                    SpecsJson = JsonSerializer.Serialize(specs),
                    CreatedAt = created.AddHours(hash % 2800),
                    Category = existing[item.Cat],
                    Brand = brands[item.Brand]
                });
                skus.Add(sku);
                slugs.Add(slug);
                added++;
            }
            if (added > 0) await db.SaveChangesAsync();

            // 4. The two original products get specs so they draw properly
            await PatchAsync(db, "ESP32-DEVKIT-V1", "Chip=ESP32 dual-core 240MHz;Wireless=Wi-Fi, BT;Flash=4MB;_pins=30;_label=ESP32", true);
            await PatchAsync(db, "MPU6050-GY521", "Axes=6;Interface=I2C;Voltage=3.3-5V;_label=6050", true);
        }

        private static async Task PatchAsync(AppDbContext db, string sku, string specs, bool featured)
        {
            var p = await db.Products.FirstOrDefaultAsync(x => x.Sku == sku);
            if (p == null || p.SpecsJson != null) return;
            p.SpecsJson = JsonSerializer.Serialize(ParseSpecs(specs));
            p.IsFeatured = featured;
            await db.SaveChangesAsync();
        }

        private static Dictionary<string, string> ParseSpecs(string s) =>
            s.Split(';', StringSplitOptions.RemoveEmptyEntries)
             .Select(kv => kv.Split('=', 2))
             .Where(a => a.Length == 2)
             .ToDictionary(a => a[0].Trim(), a => a[1].Trim());

        public static string Slugify(string text)
        {
            var map = new Dictionary<char, string> { ['Ω'] = "ohm", ['µ'] = "u", ['°'] = "deg", ['±'] = "", ['²'] = "2", ['½'] = "half", ['·'] = "", ['⇄'] = "" };
            var sb = new System.Text.StringBuilder();
            foreach (var ch in text.ToLowerInvariant())
            {
                if (map.TryGetValue(ch, out var r)) sb.Append(r);
                else if (char.IsAsciiLetterOrDigit(ch)) sb.Append(ch);
                else if (ch == '.') sb.Append('-');
                else sb.Append('-');
            }
            var slug = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "-{2,}", "-").Trim('-');
            return slug.Length > 200 ? slug[..200] : slug;
        }

        private static uint StableHash(string s)
        {
            uint h = 2166136261;
            foreach (var ch in s) { h ^= ch; h *= 16777619; }
            return h;
        }
    }
}
