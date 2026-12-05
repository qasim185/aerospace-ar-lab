using System;
using System.Collections.Generic;
using UnityEngine;

namespace AerospaceShowcase
{
    [Serializable]
    public class PartKnowledge
    {
        public string PartId;
        public string DisplayName;
        public string ModelName;
        public string Subsystem;
        public string Category;
        public string RoleSummary;
        public string TechnicalSpecs;
        public string OperatingConditions;
        public int AssemblyOrder;
        public string AssemblyNotes;
        public Color AccentColor;
    }

    public static class PartKnowledgeDatabase
    {
        private static readonly Dictionary<string, PartKnowledge> ExactEntries =
            new Dictionary<string, PartKnowledge>(StringComparer.OrdinalIgnoreCase);

        private static bool _initialized;

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            PopulateStationKnowledge();
            PopulateRaptorKnowledge();
        }

        public static PartKnowledge GetKnowledge(string rawObjectName, string subsystemFolder, string modelName)
        {
            EnsureInitialized();

            string key = CleanKey(rawObjectName);
            if (ExactEntries.TryGetValue(key, out var exact))
                return exact;

            // Prefix/pattern match for Raptor's 170 sub-components
            return BuildSmartRaptorEntry(key, subsystemFolder, modelName);
        }

        private static string CleanKey(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Unknown_Part";
            int idx = name.IndexOf(" (Instance)", StringComparison.Ordinal);
            return idx >= 0 ? name.Substring(0, idx).Trim() : name.Trim();
        }

        private static void Add(PartKnowledge k)
        {
            ExactEntries[k.PartId] = k;
        }

        private static void PopulateStationKnowledge()
        {
            Color colHangar   = new Color(0.25f, 0.78f, 1.00f);
            Color colHabitat  = new Color(0.22f, 0.90f, 0.65f);
            Color colSpine    = new Color(0.65f, 0.72f, 0.85f);
            Color colPower    = new Color(1.00f, 0.68f, 0.22f);
            Color colCargo    = new Color(0.76f, 0.50f, 1.00f);

            Add(new PartKnowledge
            {
                PartId = "Station_CentralSpine_PrimaryArms",
                DisplayName = "Central Spine & Primary Support Arms",
                ModelName = "Babbage Space Station",
                Subsystem = "03 · Central Spine & Supports",
                Category = "Primary Load-Bearing Backbone",
                RoleSummary = "Forms the rigid zero-gravity longitudinal backbone of Babbage Station, transmitting structural loads, power buses, and pressurized transit corridors from the forward hangar to the aft reactor.",
                TechnicalSpecs = "Length: 74.2 m scale-equivalent | Material: Titanium-aluminide box truss with Whipple micrometeoroid shielding | Integrated dual maglev crew transfer rails.",
                OperatingConditions = "Vacuum external (-150°C to +120°C thermal swing), 101.3 kPa pressurized internal transfer tube, microgravity core axis.",
                AssemblyOrder = 1,
                AssemblyNotes = "Core foundation assembly. Install first before mounting structural conduits, habitat bearing hubs, or aft power modules.",
                AccentColor = colSpine
            });

            Add(new PartKnowledge
            {
                PartId = "Station_StructuralFrames_Conduits",
                DisplayName = "Structural Frames & Utility Conduits",
                ModelName = "Babbage Space Station",
                Subsystem = "03 · Central Spine & Supports",
                Category = "Secondary Truss & Utilities",
                RoleSummary = "External exoskeleton framework carrying high-voltage power trunks, cryogenic coolant manifolds, life-support gas lines, and fiber-optic telemetry bundles along the station body.",
                TechnicalSpecs = "Triangulated carbon-composite struts | Redundant 400V DC busbars | Dual-loop ammonia/water thermal transport pipes.",
                OperatingConditions = "Continuous thermal cycling in orbital sunlight/eclipse; pressure-rated coolant loops at 18 bar.",
                AssemblyOrder = 2,
                AssemblyNotes = "Lock onto Central Spine anchor nodes prior to installing habitat ring bearings and solar wings.",
                AccentColor = colSpine
            });

            Add(new PartKnowledge
            {
                PartId = "Station_Forward_HangarHub",
                DisplayName = "Forward Hangar & Docking Hub",
                ModelName = "Babbage Space Station",
                Subsystem = "01 · Forward Hangar & Docking",
                Category = "Spacecraft Arrival & Airlock Complex",
                RoleSummary = "Pressurized zero-G docking bay and observation hub at the bow of the station. Receives orbital shuttles, freighters, and crew capsules with automated guidance beacons and docking collars.",
                TechnicalSpecs = "Diameter: 13.8 m | Length: 21.9 m | Multi-port IDSS docking frames, armored blast bay doors, panoramic flight-control observation deck.",
                OperatingConditions = "Cyclically depressurized hangar bay (0 to 101 kPa) with magnetic capture clamps and thermal seal bulkheads.",
                AssemblyOrder = 3,
                AssemblyNotes = "Mate aft docking collar to the forward node of the Central Spine before attaching the Primary Habitat Ring.",
                AccentColor = colHangar
            });

            Add(new PartKnowledge
            {
                PartId = "Station_SecondaryRing_SupportArms",
                DisplayName = "Secondary Ring Support Arms & Bearing Hubs",
                ModelName = "Babbage Space Station",
                Subsystem = "03 · Central Spine & Supports",
                Category = "Rotary Bearing & Spoke Assembly",
                RoleSummary = "Precision electromagnetic rotary couplings and pressurized elevator spokes linking the stationary central spine to the counter-rotating secondary habitat rings.",
                TechnicalSpecs = "Frictionless superconducting magnetic bearings | 4 radial elevator shafts with zero-G to artificial-G transition chambers.",
                OperatingConditions = "Continuous counter-rotation transfer; hermetically sealed rotary pressure locks rated for 10,000+ cycles.",
                AssemblyOrder = 4,
                AssemblyNotes = "Align magnetic bearing races with Central Spine mid-section mounts before sliding on Secondary Habitat Rings.",
                AccentColor = colSpine
            });

            Add(new PartKnowledge
            {
                PartId = "Station_HabitatRing_Primary",
                DisplayName = "Primary Rotating Habitat Ring",
                ModelName = "Babbage Space Station",
                Subsystem = "02 · Habitat Rings",
                Category = "Centrifugal Living & Command Torus",
                RoleSummary = "Main large-diameter centrifuge generating Earth-like artificial gravity for long-duration crew quarters, hydroponics bays, medical facilities, and command lounges.",
                TechnicalSpecs = "Outer Diameter: 52.0 m | Rotation: ~4.2 RPM (~0.5–0.8G rim gravity) | Multi-deck radiation-shielded aluminum-lithium pressure hull.",
                OperatingConditions = "Shirtsleeve 21°C, 21% O2 / 79% N2 atmosphere at 101.3 kPa; continuous centrifugal hoop tension.",
                AssemblyOrder = 5,
                AssemblyNotes = "Install onto forward primary spine spokes; balance mass distribution symmetrically prior to spin-up.",
                AccentColor = colHabitat
            });

            Add(new PartKnowledge
            {
                PartId = "Station_HabitatRing_Secondary_01",
                DisplayName = "Secondary Habitat Ring (Alpha)",
                ModelName = "Babbage Space Station",
                Subsystem = "02 · Habitat Rings",
                Category = "Counter-Rotating Crew & Lab Ring",
                RoleSummary = "Forward mid-station centrifuge providing lunar/Martian partial-gravity research laboratories and crew billets while counter-rotating to cancel net angular momentum.",
                TechnicalSpecs = "Outer Diameter: 26.2 m | Counter-rotating torque-balanced with Ring Beta | Modular interior lab racks.",
                OperatingConditions = "0.38G Martian-equivalent centrifugal environment; isolated acoustic and vibration damping mounts.",
                AssemblyOrder = 6,
                AssemblyNotes = "Slide axially onto forward Secondary Ring Support Arms and engage rotary airlock seals.",
                AccentColor = colHabitat
            });

            Add(new PartKnowledge
            {
                PartId = "Station_HabitatRing_Secondary_02",
                DisplayName = "Secondary Habitat Ring (Beta)",
                ModelName = "Babbage Space Station",
                Subsystem = "02 · Habitat Rings",
                Category = "Counter-Rotating Engineering Ring",
                RoleSummary = "Aft mid-station centrifuge paired with Ring Alpha to maintain zero net gyroscopic torque during station attitude maneuvers while housing engineering workshops and crew quarters.",
                TechnicalSpecs = "Outer Diameter: 26.2 m | Matched inertia profile to Ring Alpha | Dedicated emergency shelter core.",
                OperatingConditions = "0.38G centrifugal environment; synchronized angular momentum feedback with station reaction wheels.",
                AssemblyOrder = 7,
                AssemblyNotes = "Mount onto aft Secondary Ring Support Arms; verify counter-rotation clearance with Ring Alpha.",
                AccentColor = colHabitat
            });

            Add(new PartKnowledge
            {
                PartId = "Station_SolarArray_Panels",
                DisplayName = "Photovoltaic Solar Array Panels",
                ModelName = "Babbage Space Station",
                Subsystem = "04 · Power & Thermal",
                Category = "Auxiliary Solar Power Generation",
                RoleSummary = "High-efficiency multi-junction solar wings providing continuous auxiliary electrical power, battery charging, and redundant life-support bus backup.",
                TechnicalSpecs = "Span: 33.9 m | Triple-junction GaAs photovoltaic cells (~34% efficiency) | Output: ~480 kW peak electrical.",
                OperatingConditions = "Direct solar irradiance (1,361 W/m²); automatic sun-tracking rotary beta gimbals.",
                AssemblyOrder = 8,
                AssemblyNotes = "Mount onto forward-mid power pylon yokes with clear line-of-sight away from habitat ring shadows.",
                AccentColor = colPower
            });

            Add(new PartKnowledge
            {
                PartId = "Station_CargoModules_Triangular",
                DisplayName = "Triangular Cargo & Science Modules",
                ModelName = "Babbage Space Station",
                Subsystem = "05 · Cargo & Science Modules",
                Category = "Zero-G Logistics & Microgravity Labs",
                RoleSummary = "Clustered external logistics pods and microgravity manufacturing bays arranged symmetrically around the aft spine for propellant storage, spare parts, and orbital science payloads.",
                TechnicalSpecs = "Modular faceted pressure vessels | Standardized robotic grapple fixtures | Cryogenic & dry-cargo bay partitions.",
                OperatingConditions = "Microgravity (<10⁻⁴ G); thermally regulated equipment racks with external robotic servicing rails.",
                AssemblyOrder = 9,
                AssemblyNotes = "Latch modular cargo bays onto the aft spine attachment trunnions in balanced radial pairs.",
                AccentColor = colCargo
            });

            Add(new PartKnowledge
            {
                PartId = "Station_ThermalRadiator_Fins",
                DisplayName = "Thermal Radiator Rejection Fins",
                ModelName = "Babbage Space Station",
                Subsystem = "04 · Power & Thermal",
                Category = "Active Waste-Heat Rejection",
                RoleSummary = "Radial high-emissivity heat-pipe panels radiating megawatts of waste heat from the aft reactor core and station life-support chillers directly into deep space via infrared emission.",
                TechnicalSpecs = "Span: 24.6 m | Carbon-carbon composite fins with liquid-metal / ammonia heat pipes | Emissivity ε > 0.92.",
                OperatingConditions = "Operating fin temperature: 450 K – 750 K; angled edge-on to solar flux to maximize cooling efficiency.",
                AssemblyOrder = 10,
                AssemblyNotes = "Install forward of the Aft Reactor Core so heat rejection manifolds mate cleanly to the primary coolant loop.",
                AccentColor = colPower
            });

            Add(new PartKnowledge
            {
                PartId = "Station_Aft_ReactorCore",
                DisplayName = "Aft Nuclear Reactor Power Core",
                ModelName = "Babbage Space Station",
                Subsystem = "04 · Power & Thermal",
                Category = "Primary Megawatt Power Plant",
                RoleSummary = "Compact closed-Brayton space reactor positioned at the extreme aft end of the spine (maximizing distance and shadow-shielding from crew habitats) to supply primary megawatt power.",
                TechnicalSpecs = "Output: 2.5 MW electrical / 8 MW thermal | Tungsten-lithium hydride shadow radiation shield | Dual redundant turbine generators.",
                OperatingConditions = "Core coolant temp: 1,150 K | Vacuum-isolated aft boom; shadow cone protects entire forward habitable volume.",
                AssemblyOrder = 11,
                AssemblyNotes = "Final aft installation. Bolt reactor boom flange onto aft spine bulkhead and verify coolant manifold seals to Radiator Fins.",
                AccentColor = colPower
            });
        }

        private static void PopulateRaptorKnowledge()
        {
            Color colGimbal  = new Color(0.55f, 0.72f, 0.92f);
            Color colTVC     = new Color(0.95f, 0.78f, 0.25f);
            Color colCore    = new Color(1.00f, 0.42f, 0.22f);
            Color colLOX     = new Color(0.22f, 0.80f, 1.00f);
            Color colCH4     = new Color(0.32f, 0.92f, 0.56f);
            Color colDucts   = new Color(0.75f, 0.62f, 1.00f);
            Color colValves  = new Color(1.00f, 0.55f, 0.72f);

            Add(new PartKnowledge
            {
                PartId = "Core_Nozzle_Bell",
                DisplayName = "Regeneratively Cooled Nozzle Bell",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "03 · Thrust Chamber Assembly",
                Category = "Supersonic Expansion Nozzle",
                RoleSummary = "Expands superheated Mach-1+ exhaust gases exiting the throat to hypersonic velocity, converting thermal chamber energy into ~2.3 MN of sea-level thrust while circulating cryogenic liquid methane through internal wall channels.",
                TechnicalSpecs = "Expansion Ratio: ~35:1 (Sea Level) | Internal brazed/printed cooling channels | High-strength nickel superalloy jacket.",
                OperatingConditions = "Inner wall gas temp: ~3,500 K | Outer wall cooled to <400 K by supercritical CH4 flow | Exit velocity >3,200 m/s.",
                AssemblyOrder = 1,
                AssemblyNotes = "Core lower assembly. Mate nozzle throat flange to Main Combustion Chamber and connect lower CH4 regenerative supply manifold.",
                AccentColor = colCore
            });

            Add(new PartKnowledge
            {
                PartId = "Core_MainCombustionChamber",
                DisplayName = "Main Combustion Chamber (MCC)",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "03 · Thrust Chamber Assembly",
                Category = "High-Pressure Rocket Combustor",
                RoleSummary = "Heart of the Raptor engine where oxygen-rich and fuel-rich hot gases from both preburners mix and combust at extreme pressure (>300 bar) to generate ~230+ metric tons of thrust.",
                TechnicalSpecs = "Chamber Pressure: 300–350 bar (world-record operational) | Copper-chromium-zirconium (CuCrZr) inner liner with Inconel structural jacket.",
                OperatingConditions = "3,500 K stoichiometric CH4/LOX combustion | 100+ MW/m² peak throat heat flux managed by supercritical methane cooling.",
                AssemblyOrder = 2,
                AssemblyNotes = "Install directly above Nozzle Bell; pressure-test regenerative jacket seals before mating Main Injector Manifold.",
                AccentColor = colCore
            });

            Add(new PartKnowledge
            {
                PartId = "Core_MainInjector_Manifold",
                DisplayName = "Main Injector & Hot-Gas Manifold",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "03 · Thrust Chamber Assembly",
                Category = "Gas-Gas Coaxial Injector Plate",
                RoleSummary = "Uniformly injects gaseous oxygen-rich exhaust (from the LOX preburner) and gaseous methane-rich exhaust (from the CH4 preburner) through hundreds of coaxial swirl elements into the Main Combustion Chamber.",
                TechnicalSpecs = "Full-Flow Staged Combustion (FFSC) gas-gas injection | Ultra-fast atomization & mixing | Eliminates liquid droplet combustion instabilities.",
                OperatingConditions = "Inlet pressures >350 bar | Simultaneous hot oxygen-rich (~750 K) and fuel-rich (~850 K) gas streams.",
                AssemblyOrder = 3,
                AssemblyNotes = "Bolt atop Main Combustion Chamber; align CH4 hot-gas transfer ports toward the CH4 turbopump side (-X).",
                AccentColor = colCore
            });

            Add(new PartKnowledge
            {
                PartId = "LOX_Preburner",
                DisplayName = "Oxygen-Rich Preburner (OPB)",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "04 · LOX Turbopump Assembly",
                Category = "Oxidizer-Rich Staged Combustor",
                RoleSummary = "Burns almost all of the engine's liquid oxygen with a small fraction of methane to generate dense, high-pressure oxygen-rich hot gas that spins the massive LOX turbopump turbine.",
                TechnicalSpecs = "Constructed from proprietary SpaceX SX500 superalloy engineered to resist ignition/oxidation in 600+ bar hot gaseous oxygen.",
                OperatingConditions = "Pressure: ~600–700 bar | Temperature: ~750 K | Extreme oxidizing environment requiring zero-particle contamination.",
                AssemblyOrder = 4,
                AssemblyNotes = "Mount coaxially directly on top of the Main Injector Manifold before seating the LOX Turbopump Housing.",
                AccentColor = colLOX
            });

            Add(new PartKnowledge
            {
                PartId = "LOX_Turbopump_Housing",
                DisplayName = "LOX Turbopump Housing & Impeller Casing",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "04 · LOX Turbopump Assembly",
                Category = "Cryogenic Oxidizer Turbomachinery",
                RoleSummary = "Houses the high-speed centrifugal liquid oxygen pump and oxygen-rich drive turbine on a shared shaft, boosting cryogenic LOX from tank pressure (~4 bar) to over 650 bar in milliseconds.",
                TechnicalSpecs = "Shaft Power: >40 MW | Speed: ~35,000+ RPM | Mass Flow: ~500 kg/s LOX | Dual-purge helium/nitrogen inter-propellant shaft seals.",
                OperatingConditions = "Pump side: 90 K liquid oxygen (-183°C) | Turbine side: 750 K hot oxygen gas | Huge thermal gradient across single shaft.",
                AssemblyOrder = 5,
                AssemblyNotes = "Seat onto LOX Preburner flange; verify rotor clearance and torque inter-pump transfer flanges.",
                AccentColor = colLOX
            });

            Add(new PartKnowledge
            {
                PartId = "LOX_MainInlet_Duct",
                DisplayName = "LOX Main Cryogenic Inlet Duct",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "04 · LOX Turbopump Assembly",
                Category = "Primary Oxidizer Feed Intake",
                RoleSummary = "Receives subcooled liquid oxygen directly from the launch vehicle's main LOX downcomer through the gimbal interface, feeding the LOX turbopump inducer smoothly without cavitation.",
                TechnicalSpecs = "Large-bore axial intake with anti-vortex vanes | Flexible bellows joint accommodates ±15° engine gimbal deflection.",
                OperatingConditions = "Subcooled LOX at ~70–85 K, 4–6 bar inlet head pressure, ~500 kg/s flow rate.",
                AssemblyOrder = 6,
                AssemblyNotes = "Mount atop LOX Turbopump Housing coaxial with the Gimbal Lower Housing Ring.",
                AccentColor = colLOX
            });

            Add(new PartKnowledge
            {
                PartId = "CH4_Turbopump_Housing",
                DisplayName = "CH4 (Methane) Turbopump Housing",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "05 · CH4 Turbopump Assembly",
                Category = "Cryogenic Fuel Turbomachinery",
                RoleSummary = "Pressurizes subcooled liquid methane from tank pressure to >600 bar to feed both the regenerative nozzle cooling jacket and the fuel-rich preburner.",
                TechnicalSpecs = "Shaft Power: ~25–30 MW | Speed: ~40,000+ RPM | Mass Flow: ~145 kg/s subcooled liquid CH4 (3.6:1 O/F mixture ratio).",
                OperatingConditions = "Pump side: ~100 K liquid methane | High-pressure discharge volute feeding multiple parallel distribution lines.",
                AssemblyOrder = 7,
                AssemblyNotes = "Attach side-mounted CH4 Turbopump assembly to the main chamber support brackets before connecting hot-gas transfer ducts.",
                AccentColor = colCH4
            });

            Add(new PartKnowledge
            {
                PartId = "CH4_HotGas_Turbine",
                DisplayName = "CH4 Fuel-Rich Drive Turbine",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "05 · CH4 Turbopump Assembly",
                Category = "Fuel-Rich Power Turbine",
                RoleSummary = "Extracts tens of megawatts of mechanical shaft power from fuel-rich hot methane exhaust coming out of the CH4 preburner to spin the liquid methane impeller.",
                TechnicalSpecs = "Single-stage impulse/reaction superalloy bladed disk (blisk) | Clean methane burn produces almost zero soot (unlike kerosene).",
                OperatingConditions = "Inlet ~850 K fuel-rich supercritical methane gas at >550 bar; discharges via twin transfer ducts into Main Injector.",
                AssemblyOrder = 8,
                AssemblyNotes = "Couple coaxially below CH4 Turbopump Housing and align front/rear hot-gas exhaust ports.",
                AccentColor = colCH4
            });

            Add(new PartKnowledge
            {
                PartId = "CH4_Preburner",
                DisplayName = "Fuel-Rich Preburner (FPB)",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "05 · CH4 Turbopump Assembly",
                Category = "Fuel-Rich Staged Combustor",
                RoleSummary = "Combusts nearly all of the engine's liquid methane with a small controlled stream of liquid oxygen, producing hot fuel-rich gas to power the CH4 turbopump turbine.",
                TechnicalSpecs = "High-pressure Inconel combustion casing | Integrated spark/torch igniter port | Clean methalox gas eliminates coking for rapid reuse.",
                OperatingConditions = "Pressure: ~600 bar | Temperature: ~850 K | Fuel-rich mixture ratio preventing turbine blade overheating.",
                AssemblyOrder = 9,
                AssemblyNotes = "Bolt beneath CH4 Hot-Gas Turbine via the Flange Collar and connect LOX-to-CH4-Preburner feed duct.",
                AccentColor = colCH4
            });

            Add(new PartKnowledge
            {
                PartId = "CH4_Preburner_FlangeCollar",
                DisplayName = "CH4 Preburner Structural Flange Collar",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "05 · CH4 Turbopump Assembly",
                Category = "High-Pressure Bolted Joint",
                RoleSummary = "Reinforced clamp ring and metallic seal collar joining the CH4 Fuel-Rich Preburner to the CH4 Hot-Gas Turbine housing under extreme internal pressure.",
                TechnicalSpecs = "High-tensile Inconel 718 ring with metallic C-seals | Rated >700 bar burst margin.",
                OperatingConditions = "850 K internal hot gas containment with high thermal expansion clamping preload.",
                AssemblyOrder = 9,
                AssemblyNotes = "Seat metallic pressure seal ring before torquing flange bolts in a star pattern.",
                AccentColor = colCH4
            });

            Add(new PartKnowledge
            {
                PartId = "CH4_MainInlet_Duct",
                DisplayName = "CH4 Main Cryogenic Inlet Duct",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "05 · CH4 Turbopump Assembly",
                Category = "Primary Fuel Feed Intake",
                RoleSummary = "Delivers subcooled liquid methane from the vehicle tank bulkhead directly into the CH4 turbopump axial inducer.",
                TechnicalSpecs = "Thin-wall stainless/Inconel cryogenic feed duct with gimbal flex-bellows compensation.",
                OperatingConditions = "Subcooled liquid CH4 at ~95–105 K, 4–6 bar inlet pressure.",
                AssemblyOrder = 10,
                AssemblyNotes = "Connect vertically onto the top intake flange of the CH4 Turbopump Housing.",
                AccentColor = colCH4
            });

            Add(new PartKnowledge
            {
                PartId = "CH4_HotGas_TransferDuct_Front",
                DisplayName = "CH4 Hot-Gas Transfer Duct (Front)",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "05 · CH4 Turbopump Assembly",
                Category = "Fuel-Rich Hot-Gas Manifold",
                RoleSummary = "Routes high-pressure, fuel-rich hot methane gas exiting the CH4 turbine directly into the front manifold of the Main Injector.",
                TechnicalSpecs = "Thick-wall superalloy pressure duct | Streamlined low-loss internal passage.",
                OperatingConditions = "~350–400 bar, ~800 K hot fuel-rich methane gas at high velocity.",
                AssemblyOrder = 10,
                AssemblyNotes = "Install paired with Rear Hot-Gas Transfer Duct between CH4 Turbine and Main Injector.",
                AccentColor = colCH4
            });

            Add(new PartKnowledge
            {
                PartId = "CH4_HotGas_TransferDuct_Rear",
                DisplayName = "CH4 Hot-Gas Transfer Duct (Rear)",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "05 · CH4 Turbopump Assembly",
                Category = "Fuel-Rich Hot-Gas Manifold",
                RoleSummary = "Twin counterpart to the Front Transfer Duct, balancing symmetric fuel-rich hot-gas delivery into the Main Injector Manifold.",
                TechnicalSpecs = "Matched flow impedance superalloy conduit | High-pressure bolted/welded seal interfaces.",
                OperatingConditions = "~350–400 bar, ~800 K hot fuel-rich methane gas.",
                AssemblyOrder = 10,
                AssemblyNotes = "Torque simultaneously with Front Transfer Duct to avoid uneven side-loading on the turbine casing.",
                AccentColor = colCH4
            });

            Add(new PartKnowledge
            {
                PartId = "Gimbal_TopMountPlate",
                DisplayName = "Gimbal Top Thrust Mount Plate",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "01 · Gimbal & Thrust Mount",
                Category = "Vehicle Thrust Structure Interface",
                RoleSummary = "Primary mechanical anchor transferring over 230 metric tons (2.3+ MN) of axial engine thrust directly into the Starship / Super Heavy aft thrust dome.",
                TechnicalSpecs = "Forged high-strength alloy mount ring | Concentric pass-through port for the main LOX downcomer.",
                OperatingConditions = "2.3+ MN compressive launch load + rapid 15° gimbal vectoring shear loads.",
                AssemblyOrder = 11,
                AssemblyNotes = "Install onto Gimbal Bearing Blocks at the top of the engine assembly.",
                AccentColor = colGimbal
            });

            Add(new PartKnowledge
            {
                PartId = "Gimbal_LowerHousingRing",
                DisplayName = "Gimbal Lower Housing Ring",
                ModelName = "SpaceX Raptor Engine",
                Subsystem = "01 · Gimbal & Thrust Mount",
                Category = "Cardan Cross-Axis Gimbal Ring",
                RoleSummary = "Lower load-bearing collar connecting the engine's LOX pump structure to the dual-axis gimbal bearings, allowing pitch and yaw thrust vectoring.",
                TechnicalSpecs = "Precision CNC-machined structural collar | Integrated spherical bearing seats.",
                OperatingConditions = "Full engine thrust transfer plus cryogenic conduction isolation from LOX inlet.",
                AssemblyOrder = 11,
                AssemblyNotes = "Seat around the LOX Main Inlet Duct and mate to Bearing Blocks 01 & 02.",
                AccentColor = colGimbal
            });
        }

        private static PartKnowledge BuildSmartRaptorEntry(string key, string subsystemFolder, string modelName)
        {
            string niceName = key.Replace("_", " ");
            string sub = FormatSubsystem(subsystemFolder);
            Color col = GetSubsystemColor(subsystemFolder);

            if (key.StartsWith("Gimbal_", StringComparison.OrdinalIgnoreCase))
            {
                return new PartKnowledge
                {
                    PartId = key,
                    DisplayName = niceName,
                    ModelName = modelName,
                    Subsystem = sub,
                    Category = "Thrust Mount & Gimbal Joint",
                    RoleSummary = "Structural gimbal hardware enabling ±15° two-axis thrust vectoring while channeling 2.3+ MN of axial thrust into the launch vehicle thrust puck.",
                    TechnicalSpecs = "Forged aerospace nickel/titanium alloy | High-load spherical bearing & flange geometry.",
                    OperatingConditions = "Up to 2,300 kN thrust load with high-frequency acoustic vibration.",
                    AssemblyOrder = 11,
                    AssemblyNotes = "Align bearing axes orthogonal to TVC actuator planes and torque mounting fasteners.",
                    AccentColor = col
                };
            }

            if (key.StartsWith("TVC_", StringComparison.OrdinalIgnoreCase))
            {
                return new PartKnowledge
                {
                    PartId = key,
                    DisplayName = niceName,
                    ModelName = modelName,
                    Subsystem = sub,
                    Category = "Thrust Vector Control (TVC)",
                    RoleSummary = key.Contains("Actuator")
                        ? "High-force electro-mechanical / hydraulic linear actuator that swivels the entire Raptor engine in real time to steer the rocket during ascent and propulsive belly-flop landing."
                        : "Structural truss frame, clevis, or load-transfer bracket anchoring the TVC actuators to the combustion chamber and vehicle skirt.",
                    TechnicalSpecs = "Max Deflection: ±15° | Slew Rate: >20°/sec | Dual-axis orthogonal steering geometry.",
                    OperatingConditions = "High dynamic buckling/tensile steering loads during Max-Q and landing flip maneuvers.",
                    AssemblyOrder = 12,
                    AssemblyNotes = "Install after main thrust chamber and gimbal mount; verify full ±15° sweep clearance without duct interference.",
                    AccentColor = col
                };
            }

            if (key.Contains("Autogenous_Pressurization") || key.StartsWith("Pressurization_"))
            {
                return new PartKnowledge
                {
                    PartId = key,
                    DisplayName = niceName,
                    ModelName = modelName,
                    Subsystem = sub,
                    Category = "Autogenous Tank Pressurization",
                    RoleSummary = "Taps warm gaseous oxygen or methane from the engine cycle to self-pressurize the vehicle's main propellant tanks in flight, eliminating heavy helium bottles.",
                    TechnicalSpecs = "Heat-exchanger tap-off duct & pressure-rated flanges | Controlled bleed flow.",
                    OperatingConditions = "Warm gaseous propellant (300–600 K), pressure-regulated to keep vehicle tanks at ~4–6 bar.",
                    AssemblyOrder = 13,
                    AssemblyNotes = "Route along rear/upper turbopump manifold and verify flange seal integrity.",
                    AccentColor = col
                };
            }

            if (key.Contains("Regen") || key.Contains("Downcomer"))
            {
                return new PartKnowledge
                {
                    PartId = key,
                    DisplayName = niceName,
                    ModelName = modelName,
                    Subsystem = sub,
                    Category = "Regenerative Cooling Circuit",
                    RoleSummary = "Circulates ultra-cold high-pressure liquid methane down to the nozzle bell and returns heated supercritical methane back to the fuel-rich preburner, keeping the chamber walls from melting.",
                    TechnicalSpecs = "High-pressure cryogenic manifold (>500 bar) | Low-drag curved flow geometry.",
                    OperatingConditions = "Supply side ~110 K liquid CH4; return side ~350–450 K supercritical methane gas.",
                    AssemblyOrder = 13,
                    AssemblyNotes = "Connect between CH4 Turbopump outlet, Nozzle Bell lower manifold, and Main Injector/Preburner return ports.",
                    AccentColor = col
                };
            }

            if (key.StartsWith("CH4_To_Chamber") || key.StartsWith("CH4_Bypass") || key.StartsWith("CH4_FeedLine") || key.StartsWith("LOX_"))
            {
                bool isLox = key.StartsWith("LOX_", StringComparison.OrdinalIgnoreCase);
                return new PartKnowledge
                {
                    PartId = key,
                    DisplayName = niceName,
                    ModelName = modelName,
                    Subsystem = sub,
                    Category = isLox ? "High-Pressure LOX Transfer Plumbing" : "High-Pressure CH4 Propellant Plumbing",
                    RoleSummary = isLox
                        ? "Routes pressurized cryogenic liquid oxygen between the LOX turbopump discharge and the CH4/LOX preburner injectors."
                        : "Distributes high-pressure methane propellant between the CH4 turbopump, bypass lines, and combustion chamber manifolds.",
                    TechnicalSpecs = "Superalloy thick-wall tubing & precision bolted flanges | Rated >600 bar operating pressure.",
                    OperatingConditions = isLox ? "Cryogenic LOX (~90 K) at up to 650 bar." : "Cryogenic/supercritical CH4 (~105–300 K) at up to 600 bar.",
                    AssemblyOrder = 13,
                    AssemblyNotes = "Inspect metallic gasket seating before torquing flange fasteners.",
                    AccentColor = col
                };
            }

            if (key.StartsWith("Avionics_") || key.Contains("Valve") || key.Contains("Igniter"))
            {
                return new PartKnowledge
                {
                    PartId = key,
                    DisplayName = niceName,
                    ModelName = modelName,
                    Subsystem = sub,
                    Category = key.Contains("Igniter") ? "Dual Torch Ignition System" : "Propellant Valve & Control Actuation",
                    RoleSummary = key.Contains("Igniter")
                        ? "Precision metering valve feeding the integrated spark-torch igniters that reliably light both preburners and the main chamber for multiple in-flight restarts."
                        : "High-speed proportional control valve, actuator canister, or avionics controller regulating propellant flow, throttling (down to ~20%), and rapid safe engine shutdown.",
                    TechnicalSpecs = "Millisecond response closed-loop control | Radiation-hardened / vibration-isolated engine computer interface.",
                    OperatingConditions = "Cryogenic valve body mated to pneumatic/electric actuator under intense acoustic vibration (>160 dB).",
                    AssemblyOrder = 14,
                    AssemblyNotes = "Mount onto valve manifold brackets and connect pneumatic actuation and position-feedback harnesses.",
                    AccentColor = col
                };
            }

            if (key.StartsWith("ControlLine_") || key.StartsWith("Manifold_") || key.StartsWith("SensorFitting_"))
            {
                string cat = key.StartsWith("SensorFitting_")
                    ? "Telemetry & Pressure/Temp Sensor Port"
                    : key.StartsWith("Manifold_")
                        ? "Pneumatic & Instrumentation Manifold"
                        : "Pneumatic / Sensor Control Line";
                return new PartKnowledge
                {
                    PartId = key,
                    DisplayName = niceName,
                    ModelName = modelName,
                    Subsystem = sub,
                    Category = cat,
                    RoleSummary = key.StartsWith("SensorFitting_")
                        ? "High-frequency pressure transducer or thermocouple boss feeding real-time chamber/turbopump health telemetry to the engine flight controller."
                        : "Distributes pressurized purge gas, pneumatic valve actuation pressure, and instrumentation routing cleanly around the Raptor engine core.",
                    TechnicalSpecs = "Small-bore stainless/Inconel instrumentation tubing & machined distribution blocks | Leak-checked to helium mass-spectrometer standards.",
                    OperatingConditions = "High-frequency vibration environment (up to 100 Grms); rapid thermal transients during startup/shutdown.",
                    AssemblyOrder = 15,
                    AssemblyNotes = "Final dressing phase: route clear of hot exhaust surfaces and secure with vibration-damping P-clamps.",
                    AccentColor = col
                };
            }

            return new PartKnowledge
            {
                PartId = key,
                DisplayName = niceName,
                ModelName = modelName,
                Subsystem = sub,
                Category = "Aerospace Structural Component",
                RoleSummary = "Precision-engineered aerospace assembly component integrated into " + modelName + ".",
                TechnicalSpecs = "Aerospace-grade alloy construction with CAD-matched mounting interfaces.",
                OperatingConditions = "High-reliability flight environment.",
                AssemblyOrder = 15,
                AssemblyNotes = "Verify mating alignment before final lock-in.",
                AccentColor = col
            };
        }

        public static string FormatSubsystem(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "General Assembly";
            // Convert "03_ThrustChamber_Assembly" -> "03 · Thrust Chamber Assembly"
            string s = raw.Replace("_", " ");
            if (s.Length > 3 && char.IsDigit(s[0]) && char.IsDigit(s[1]) && s[2] == ' ')
                s = s.Substring(0, 2) + " · " + s.Substring(3);
            return s;
        }

        public static Color GetSubsystemColor(string subsystemFolder)
        {
            if (string.IsNullOrEmpty(subsystemFolder)) return new Color(0.35f, 0.78f, 1f);
            if (subsystemFolder.StartsWith("01")) return new Color(0.28f, 0.78f, 1.00f);
            if (subsystemFolder.StartsWith("02")) return new Color(0.24f, 0.90f, 0.65f);
            if (subsystemFolder.StartsWith("03")) return new Color(1.00f, 0.45f, 0.24f);
            if (subsystemFolder.StartsWith("04")) return new Color(1.00f, 0.72f, 0.22f);
            if (subsystemFolder.StartsWith("05")) return new Color(0.76f, 0.50f, 1.00f);
            if (subsystemFolder.StartsWith("06")) return new Color(0.45f, 0.68f, 1.00f);
            if (subsystemFolder.StartsWith("07")) return new Color(1.00f, 0.48f, 0.68f);
            return new Color(0.55f, 0.85f, 0.90f);
        }
    }
}
