#pragma once

namespace IVSDKDotNet
{
	namespace Enums
	{

		public enum class eGameVersion : uint32_t
		{
			VERSION_NONE,
			VERSION_1000 = 1000,
			VERSION_1010 = 1010,
			VERSION_1020 = 1020,
			VERSION_1030 = 1030,
			VERSION_1040 = 1040,
			VERSION_1050 = 1050,
			VERSION_1060 = 1060,
			VERSION_1070 = 1070,
			VERSION_1080 = 1080,
			VERSION_12030 = 12030,
			VERSION_12031 = 12031,
			VERSION_12032 = 12032,
			VERSION_12041 = 12041,
			VERSION_12043 = 12043,
			VERSION_12059 = 12059,
		};

		public enum class eAssembliesLocation
		{
			/// <summary>
			/// If Script.AssembliesLocation is set to GameRootDirectory, you say that the Assemblies for your Script are located within the root directory of GTA IV.
			/// </summary>
			GameRootDirectory,

			/// <summary>
			/// If Script.AssembliesLocation is set to ScriptDirectory, you say that the Assemblies for your Script are located within the scripts folder.
			/// </summary>
			ScriptsDirectory,

			/// <summary>
			/// If Script.AssembliesLocation is set to DecideManuallyForEachAssembly, you say that you want to manually give return absolut path for each Assembly that you use in your Script.
			/// </summary>
			DecideManuallyForEachAssembly,

			/// <summary>
			/// If Script.AssembliesLocation is set to Custom, you can specify your own path to the Assemblies for your Script.
			/// The path is relative to the root directory of GTA IV.
			/// Example: IVSDKDotNet\scripts\AssembliesForMyEpicScript - The Assemblies for your Script will now be loaded from the AssembliesForMyEpicScript folder.
			/// </summary>
			Custom
		};

		public enum class eKey
		{
			KEY_ESC = 1,
			KEY_1 = 2,
			KEY_2 = 3,
			KEY_3 = 4,
			KEY_4 = 5,
			KEY_5 = 6,
			KEY_6 = 7,
			KEY_7 = 8,
			KEY_8 = 9,
			KEY_9 = 10,
			KEY_0 = 11,
			KEY_MINUS = 12,
			KEY_EQUAL = 13,
			KEY_BACKSPACE = 14,
			KEY_TAB = 15,
			KEY_Q = 16,
			KEY_W = 17,
			KEY_E = 18,
			KEY_R = 19,
			KEY_T = 20,
			KEY_Y = 21,
			KEY_U = 22,
			KEY_I = 23,
			KEY_O = 24,
			KEY_P = 25,
			KEY_SQUARE_BRACKET_LEFT = 26,
			KEY_SQUARE_BRACKET_RIGHT = 27,
			KEY_ENTER = 28,
			KEY_LEFT_CTRL = 29,
			KEY_A = 30,
			KEY_S = 31,
			KEY_D = 32,
			KEY_F = 33,
			KEY_G = 34,
			KEY_H = 35,
			KEY_J = 36,
			KEY_K = 37,
			KEY_L = 38,
			KEY_SEMI_COLON = 39,
			KEY_APOSTROPHE = 40,
			KEY_GRAVE = 41,
			KEY_LEFT_SHIFT = 42,
			KEY_BACKSLASH = 43,
			KEY_Z = 44,
			KEY_X = 45,
			KEY_C = 46,
			KEY_V = 47,
			KEY_B = 48,
			KEY_N = 49,
			KEY_M = 50,
			KEY_COMMA = 51,
			KEY_PERIOD = 52,
			KEY_FORWARDSLASH = 53,
			KEY_RIGHT_SHIFT = 54,
			KEY_ASTERISK = 55,
			KEY_LEFT_ALT = 56,
			KEY_SPACE = 57,
			KEY_CAPS_LOCK = 58,
			KEY_F1 = 59,
			KEY_F2 = 60,
			KEY_F3 = 61,
			KEY_F4 = 62,
			KEY_F5 = 63,
			KEY_F6 = 64,
			KEY_F7 = 65,
			KEY_F8 = 66,
			KEY_F9 = 67,
			KEY_F10 = 68,
			KEY_NUMLOCK = 69,
			KEY_SCROLL_LOCK = 70,
			KEY_NUMPAD_7 = 71,
			KEY_NUMPAD_8 = 72,
			KEY_NUMPAD_9 = 73,
			KEY_NUMPAD_MINUS = 74,
			KEY_NUMPAD_4 = 75,
			KEY_NUMPAD_5 = 76,
			KEY_NUMPAD_6 = 77,
			KEY_NUMPAD_PLUS = 78,
			KEY_NUMPAD_1 = 79,
			KEY_NUMPAD_2 = 80,
			KEY_NUMPAD_3 = 81,
			KEY_NUMPAD_0 = 82,
			KEY_NUMPAD_PERIOD = 83,
	
			KEY_F11 = 87,
			KEY_F12 = 88,
			KEY_F13 = 100,//			(NEC PC98)
			KEY_F14 = 101,//			(NEC PC98)
			KEY_F15 = 102,//			(NEC PC98)
	
			KEY_PAUSE = 119,//			Might Be Wrong Pause and Break acts as different keys
	
			KEY_KANA = 112,//			(Japanese keyboard)
			KEY_CONVERT = 121,//		(Japanese keyboard)
			KEY_NOCONVERT = 123,//		(Japanese keyboard)
			KEY_YEN = 125,//			(Japanese keyboard)
			KEY_NUMPAD_EQUAL = 141,//	(NEC PC98) = on numeric keypad
			KEY_CIRCUMFLEX = 144,//		(Japanese keyboard)
			KEY_AT = 145,//				(NEC PC98)
			KEY_COLON = 146,//			(NEC PC98)
			KEY_UNDERLINE = 147,//		(NEC PC98)
			KEY_KANJI = 148,//			(Japanese keyboard)
			KEY_STOP = 149,//			(NEC PC98)
			KEY_AX = 150,//				(Japan AX)
			KEY_UNLABELED = 151,//		(J3100)
			KEY_NUMPAD_ENTER = 156,
			KEY_RIGHT_CTRL = 157,
			KEY_NUMPAD_COMMA = 179,//	(NEC PC98) , on numeric keypad
			KEY_NUMPAD_FORWARDSLASH = 181,
			KEY_SYSRQ = 183,
			KEY_RIGHT_ALT = 184,
			KEY_HOME = 199,
			KEY_ARROW_UP = 200,
			KEY_PAGEUP = 201,
			KEY_ARROW_LEFT = 203,
			KEY_ARROW_RIGHT = 205,
			KEY_END = 207,
			KEY_ARROW_DOWN = 208,
			KEY_PAGEDOWN = 209,
			KEY_INSERT = 210,
			KEY_DELETE = 211,
			KEY_LEFT_WINDOWS = 219,//	Left Windows key
			KEY_RIGHT_WINDOWS = 220,//	Right Windows key
			KEY_APPMENU = 221,//		AppMenu key
	
			//Other Key Definitions
			KEY_NUMPAD_HOME = 71,
			KEY_NUMPAD_UP = 72,
			KEY_NUMPAD_PAGEUP = 73,
			KEY_NUMPAD_LEFT = 75,
			KEY_NUMPAD_RIGHT = 77,
			KEY_NUMPAD_END = 79,
			KEY_NUMPAD_DOWN = 80,
			KEY_NUMPAD_PAGEDOWN = 81,
			KEY_NUMPAD_INSERT = 82,
			KEY_NUMPAD_DELETE = 83,
			KEY_PRTSC = 183,
		};

		public enum class eButton
		{
			BUTTON_LB = 4,
			BUTTON_LT = 5,
			BUTTON_RB = 6,
			BUTTON_RT = 7,
			BUTTON_DPAD_UP = 8,
			BUTTON_DPAD_DOWN = 9,
			BUTTON_DPAD_LEFT = 10,
			BUTTON_DPAD_RIGHT = 11,
			BUTTON_START = 12,
			BUTTON_BACK = 13,
	
#if PLATFORM == PLATFORM_X360 || PLATFORM == PLATFORM_PC
			BUTTON_X = 14,
#elif PLATFORM == PLATFORM_PS3
			BUTTON_X = 16,
#endif
	
			BUTTON_Y = 15,
			BUTTON_A = 16,
			BUTTON_B = 17,
			STICK_LEFT = 18,
			STICK_RIGHT = 19,
	
			BUTTON_L1 = 4,
			BUTTON_L2 = 5,
			BUTTON_R1 = 6,
			BUTTON_R2 = 7,
			BUTTON_SELECT = 13,
			BUTTON_SQUARE = 14,
			BUTTON_TRIANGLE = 15,
			BUTTON_O = 17,
	
	};

		public enum class eWeaponType
		{
			WEAPON_UNARMED,
			WEAPON_BASEBALLBAT,
			WEAPON_POOLCUE,
			WEAPON_KNIFE,
			WEAPON_GRENADE,
			WEAPON_MOLOTOV,
			WEAPON_ROCKET,
			WEAPON_PISTOL,
			WEAPON_UNUSED0,
			WEAPON_DEAGLE,
			WEAPON_SHOTGUN,
			WEAPON_BARETTA,
			WEAPON_MICRO_UZI,
			WEAPON_MP5,
			WEAPON_AK47,
			WEAPON_M4,
			WEAPON_SNIPERRIFLE,
			WEAPON_M40A1,
			WEAPON_RLAUNCHER,
			WEAPON_FTHROWER,
			WEAPON_MINIGUN,
			WEAPON_EPISODIC_1,//Grenade Launcher TLAD/TBOGT
			WEAPON_EPISODIC_2,//Sweeper Shotgun TLAD
			WEAPON_EPISODIC_3,
			WEAPON_EPISODIC_4,//POOL CUE TLAD
			WEAPON_EPISODIC_5,//Grenade From the Grenade Launcher TLAD/TBOGT
			WEAPON_EPISODIC_6,//Sawnoff Shotgun TLAD
			WEAPON_EPISODIC_7,//Automatic 9mm TLAD
			WEAPON_EPISODIC_8,//Pipe Bomb TLAD
			WEAPON_EPISODIC_9,//.44 Pistol TBOGT
			WEAPON_EPISODIC_10,//Explosive AA12 TBOGT
			WEAPON_EPISODIC_11,//AA12 TBOGT
			WEAPON_EPISODIC_12,//P-90 TBOGT
			WEAPON_EPISODIC_13,//Golden Uzi TBOGT
			WEAPON_EPISODIC_14,//M249 TBOGT
			WEAPON_EPISODIC_15,//Explosive Sniper TBOGT
			WEAPON_EPISODIC_16,//Sticky Bombs TBOGT
			WEAPON_EPISODIC_17,//BUZZARD (heli) rocket launcher/null TBOGT
			WEAPON_EPISODIC_18,//BUZZARD (heli) rocket for BUZZARD rocket launcher/freeze TBOGT
			WEAPON_EPISODIC_19,//BUZZARD (heli) minigun TBOGT
			WEAPON_EPISODIC_20,//APC cannon TBOGT
			WEAPON_EPISODIC_21,//Parachute TBOGT
			WEAPON_EPISODIC_22,
			WEAPON_EPISODIC_23,
			WEAPON_EPISODIC_24,
			WEAPON_CAMERA,
			WEAPON_OBJECT,
			WEAPON_WEAPONTYPE_LAST_WEAPONTYPE,
			WEAPON_ARMOUR,
			WEAPON_RAMMEDBYCAR,
			WEAPON_RUNOVERBYCAR,
			WEAPON_EXPLOSION,
			WEAPON_UZI_DRIVEBY,
			WEAPON_DROWNING,
			WEAPON_FALL,
			WEAPON_UNIDENTIFIED,
			WEAPON_ANYMELEE,
			WEAPON_ANYWEAPON,
		};

		public enum class eWeather
		{
			WEATHER_EXTRA_SUNNY,
			WEATHER_SUNNY,
			WEATHER_SUNNY_WINDY,
			WEATHER_CLOUDY,
			WEATHER_RAINING,
			WEATHER_DRIZZLE,
			WEATHER_FOGGY,
			WEATHER_LIGHTNING,
			WEATHER_EXTRA_SUNNY_2,
			WEATHER_SUNNY_WINDY_2
		};

		public enum class eFloatStatistic
		{
			STAT_GAME_PROGRESS = 0,                     //Game progress
			STAT_ROMAN_LIKE = 1,                    //Roman like
			STAT_ROMAN_RESPECT = 2,                     //Roman respect
			STAT_ROMAN_MISSION_PROGRESS = 3,                //Roman mission progress
			STAT_VLAD_MISSION_PROGRESS = 4,                 //Vlad mission progress
			STAT_JACOB_LIKE = 5,                    //Jacob like
			STAT_JACOB_RESPECT = 6,                     //Jacob respect
			STAT_JACOB_MISSION_PROGRESS = 7,                //Jacob mission progress
			STAT_FAUSTIN_MISSION_PROGRESS = 8,              //Faustin mission progress
			STAT_MANNY_MISSION_PROGRESS = 9,                //Manny mission progress
			STAT_ELIZABETA_MISSION_PROGRESS = 10,               //Elizabeta mission progress
			STAT_DWAYNE_LIKE = 11,                      //Dwayne like
			STAT_DWAYNE_RESPECT = 12,                   //Dwayne respect
			STAT_DWAYNE_MISSION_PROGRESS = 13,              //Dwayne mission progress
			STAT_BRUCIE_LIKE = 14,                      //Brucie like
			STAT_BRUCIE_RESPECT = 15,                   //Brucie respect
			STAT_BRUCIE_MISSION_PROGRESS = 16,              //Brucie mission progress
			STAT_PLAYBOY_MISSION_PROGRESS = 17,             //Playboy mission progress
			STAT_FRANCIS_MISSION_PROGRESS = 18,             //Francis mission progress
			STAT_ULPC_MISSION_PROGRESS = 19,                //U.L.P.C. mission progress
			STAT_PACKIE_LIKE = 20,                      //Packie like
			STAT_PACKIE_RESPECT = 21,                   //Packie respect
			STAT_PACKIE_MISSION_PROGRESS = 22,              //Packie mission progress
			STAT_RAY_MISSION_PROGRESS = 23,                 //Ray mission progress
			STAT_GERRY_MISSION_PROGRESS = 24,               //Gerry mission progress
			STAT_DERRICK_MISSION_PROGRESS = 25,             //Derrick mission progress
			STAT_BERNIE_MISSION_PROGRESS = 26,              //Bernie mission progress
			STAT_BELL_MISSION_PROGRESS = 27,                //Bell mission progress
			STAT_GAMBETTI_MISSION_PROGRESS = 28,            //Gambetti mission progress
			STAT_JIMMY_MISSION_PROGRESS = 29,               //Jimmy mission progress
			STAT_CARMEN_ORTIZ_FONDNESS = 30,                //Carmen Ortiz fondness
			STAT_CARMEN_TRUST = 31,                     //Carmen trust
			STAT_ALEX_CHILTON_FONDNESS = 32,                //Alex Chilton fondness
			STAT_ALEX_TRUST = 33,                       //Alex trust
			STAT_KIKI_JENKINS_FONDNESS = 34,                //Kiki Jenkins fondness
			STAT_KIKI_TRUST = 35,                       //Kiki trust
			STAT_MICHELLE_FONDNESS = 36,                //Michelle fondness
			STAT_MICHELLE_TRUST = 37,                   //Michelle trust
			STAT_KATE_FONDNESS = 38,                    //Kate fondness
			STAT_KATE_TRUST = 39,                       //Kate trust
			STAT_SHOOTING_ACCURACY = 40,                //Shooting accuracy
			STAT_KILLS_PERCENT_IN_FREE_AIM = 41,            //Kills % in free aim
			STAT_BIKE_OR_CAR_AVERAGE_SPEED = 42,            //Bike/Car Average speed
			STAT_PLAYING_TIME = 44,                     //Playing time
			STAT_LONGEST_COP_CHASE_TIME = 45,               //Longest cop chase time
			STAT_TIME_WANTED_ON_6_STARS = 46,               //Time wanted on 6 stars
			STAT_LAST_COP_CHASE_TIME = 47,                  //Last cop chase time
			STAT_TIME_SPENT_IN_THE_WATER = 49,              //Time spent in the water
			STAT_TIME_SPENT_SHOPPING = 50,                  //Time spent shopping
			STAT_TIME_SPENT_IN_COVER = 51,                  //Time spent in cover
			STAT_POOL_PLAYED_TIME = 52,                 //Pool played time
			STAT_DARTS_TIME_PLAYED = 53,                //Darts time played
			STAT_BOWLING_TIME_PLAYED = 54,                  //Bowling time played
			STAT_TOTAL_RACE_TIME = 55,                  //Total race time
			STAT_SOUTH_BROKER_RECORD = 56,                  //South Broker record
			STAT_AIRPORT_RUN_RECORD = 57,                   //Airport Run record
			STAT_DUKES_BOULEVARD_RECORD = 58,               //Dukes Boulevard record
			STAT_SOUTH_ALGONQUIN_RECORD = 59,               //South Algonquin record
			STAT_STAR_JUNCTION_RECORD = 60,                 //Star Junction record
			STAT_ROAD_TO_BOHAN_RECORD = 61,                 //Road to Bohan record
			STAT_NORTH_ALDERNEY_RECORD = 62,                //North Alderney record
			STAT_ELEVATED_RECORD = 63,                  //Elevated record
			STAT_SOUTH_ALDERNEY_RECORD = 64,                //South Alderney record
			STAT_QUB3D_TIME_PLAYED = 65,                //QUB3D time played
			STAT_BOATING_TIME = 66,                     //Boating time
			STAT_HELI_RIDE_TIME = 67,                   //Heli ride time
			STAT_TIME_SPENT_ON_INTERNET = 68,               //Time spent on internet
			STAT_TIME_SPENT_CALLING = 69,                   //Time spent calling
			STAT_TIME_SPENT_WALKING = 70,                   //Time spent walking
			STAT_TIME_SPENT_DRIVING_CAR = 71,               //Time spent driving car
			STAT_TIME_SPENT_DRIVING_HELI = 72,              //Time spent driving heli
			STAT_TIME_SPENT_DRIVING_BIKE = 73,              //Time spent driving bike
			STAT_TIME_SPENT_DRIVING_BOAT = 74,              //Time spent driving boat
			STAT_TIME_SPENT_SWIMING = 75,                   //Time spent swiming
			STAT_MILES_BY_HELICOPTER = 76,                  //Miles by helicopter
			STAT_MILES_BY_CAR = 77,                     //Miles by car
			STAT_MILES_BY_BIKE = 78,                    //Miles by bike
			STAT_MILES_BY_BOAT = 79,                    //Miles by boat
			STAT_MILES_ON_FOOT = 80,                    //Miles on foot
			STAT_MILES_SWAM = 81,                       //Miles swam
			STAT_LONGEST_2WHEEL_STUNT = 82,                 //Longest 2wheel stunt
			STAT_LONGEST_BIKE_STOPPIE = 83,                 //Longest bike stoppie
			STAT_LONGEST_BIKE_WHEELIE = 84,                 //Longest bike wheelie
			STAT_MILES_BY_TRAIN = 85,                   //Miles by train
			STAT_MILES_AS_TAXI_PASSENGER = 86,              //Miles as taxi passenger
			STAT_FARTHEST_JUMP_DISTANCE = 87,               //Farthest jump distance
			STAT_HIGHEST_JUMP_REACHED = 88,                 //Highest jump reached
			STAT_LONGEST_FREE_FALL = 89,                //Longest free fall
			STAT_SPENT_ON_PAY_N_SPRAY = 90,                 //Spent on Pay 'n' Spray
			STAT_SPENT_ON_DATES = 91,                   //Spent on dates
			STAT_SPENT_BUYING_CLOTHES = 92,                 //Spent buying clothes
			STAT_MADE_FROM_MISSIONS = 93,                   //Made from missions
			STAT_SPENT_IN_BARS_AND_CLUBS = 94,              //Spent in bars & clubs
			STAT_SPENT_ON_PROSTITUTES = 95,                 //Spent on prostitutes
			STAT_SPENT_IN_STRIP_CLUBS = 96,                 //Spent in strip clubs
			STAT_SPENT_ON_FOOD = 97,                    //Spent on food
			STAT_SPENT_ON_TAXIS = 98,                   //Spent on taxis
			STAT_MONEY_LOST_ON_STREET_RACES = 99,               //Money lost on street races
			STAT_MADE_FROM_VIGILANTE = 100,                 //Made from vigilante
			STAT_SPENT_ON_COP_BRIDES = 101,                 //Spent on cop brides
			STAT_SPENT_ON_HEALTH_CARE = 102,                //Spent on health care
			STAT_GIVEN_TO_TRAMPS = 103,                 //Given to tramps
			STAT_SPENT_ON_VENDORS = 104,                //Spent on vendors
			STAT_SPENT_ON_BINOCULARS = 105,                 //Spent on binoculars
			STAT_SPENT_IN_GUN_SHOP = 106,                   //Spent in gun shop
			STAT_MOST_SPENT_ON_A_DATE = 107,                //Most spent on a date
			STAT_CURRENT_MONEY = 108,                   //Current money
			STAT_MADE_FROM_STREET_RACES = 109,              //Made from street races
			STAT_TOTAL_PROGRESS = 110,                  //Total progress
			STAT_LONGEST_STOPPIE_TIME = 111,                //Longest stoppie time
			STAT_LONGEST_WHEELIE_TIME = 112,                //Longest wheelie time
			STAT_LONGEST_2WHEEL_TIME = 113,                 //Longest 2wheel time
			STAT_FLIGHT_TIME = 114,                     //Flight time
			STAT_RESPECT_TOTAL = 115,                   //Respect total
			STAT_MONEY_MADE_FROM_USJS = 116,                //Money made from USJs
			STAT_PICKED_UP_ON_STREET = 117,                 //Picked up on street
			STAT_LONGEST_NON_STOP_GAME = 118,               //Longest non-stop game
			STAT_MADE_FROM_VEHICLE_THEFTS = 119,            //Made from vehicle thefts
			STAT_MADE_FROM_RANDOM_PEDS = 120,               //Made from random peds
			COUNT
		};
		public enum class eIntStatistic
		{
			STAT_MISSIONS_PASSED = 253,                 //Missions passed
			STAT_MISSIONS_FAILED = 254,                 //Missions failed
			STAT_MISSIONS_ATTEMPTED = 255,                  //Missions attempted
			STAT_REPLAYS_USED = 256,                    //Replays used
			STAT_PEOPLE_KILLED = 257,                   //People killed
			STAT_NUMBER_OF_TAXI_FARES_COMPLETED = 258,          //Number of Taxi Fares completed
			STAT_TIMES_CHEATED = 259,                   //Times cheated
			STAT_DAYS_PASSED = 260,                     //Days passed
			STAT_TIMES_DIED = 261,                      //Times died
			STAT_PEOPLE_RUN_DOWN = 262,                 //People run down
			STAT_FLIPS_DONE_IN_A_VEHICLE = 264,             //Flips done in a vehicle
			STAT_MOST_VEHICLE_AIR_SPINS = 265,              //Most vehicle air spins
			STAT_AIR_LAUNCHES = 266,                    //Air launches
			STAT_HELICOPTER_TOURS_TAKEN = 267,              //Helicopter tours taken
			STAT_TAXIS_HAILED = 268,                    //Taxis hailed
			STAT_STUNT_JUMPS_FOUND = 269,                   //Stunt jumps found
			STAT_STUNT_JUMPS_COMPLETED = 270,               //Stunt jumps completed
			STAT_KILLS_SINCE_LAST_SAVE = 271,               //Kills since last save
			STAT_FIRES_STARTED = 272,                   //Fires started
			STAT_CRIMINALS_KILLED = 273,                //Criminals killed
			STAT_CARS_STOLEN = 274,                     //Cars stolen
			STAT_BIKES_STOLEN = 275,                    //Bikes stolen
			STAT_BOATS_STOLEN = 276,                    //Boats stolen
			STAT_HELICOPTERS_STOLEN = 277,                  //Helicopters stolen
			STAT_STARS_ATTAINED = 278,                  //Stars attained
			STAT_STARS_EVADED = 279,                    //Stars evaded
			STAT_VEHICLES_EXPORTED = 280,                   //Vehicles exported
			STAT_NUMBER_OF_BRIDGES_FLOWN_UNDER = 281,           //Number of bridges flown under
			STAT_PAY_N_SPRAY_VISITS = 282,                  //Pay 'n' Spray visits
			STAT_TIMES_GOT_DRUNK = 283,                 //Times got drunk
			STAT_DRUG_PACKAGES_DELIVERED = 284,             //Drug packages delivered
			STAT_CARS_SOLD_TO_STEVIE = 285,                 //Cars sold to Stevie
			STAT_RANDOM_CHARACTERS_MET = 286,               //Random characters met
			STAT_BULLETS_FIRED = 287,                   //Bullets fired
			STAT_BULLETS_HIT = 288,                     //Bullets hit
			STAT_KILLS_BY_HEADSHOTS = 289,                  //Kills by headshots
			STAT_MELEE_KILLS = 290,                     //Melee kills
			STAT_ARMED_KILLS = 291,                     //Armed kills
			STAT_SUCCESSFUL_COUNTERS = 292,                 //Successful counters
			STAT_NUMBER_OF_EXPLOSIONS = 293,                //Number of explosions
			STAT_CARS_EXPLODED = 294,                   //Cars exploded
			STAT_BIKES_EXPLODED = 295,                  //Bikes exploded
			STAT_BOATS_EXPLODED = 296,                  //Boats exploded
			STAT_HELICOPTERS_EXPLODED = 297,                //Helicopters exploded
			STAT_TIRES_POPPED_BY_GUNSHOT = 298,             //Tires popped by gunshot
			STAT_WEAPONS_PICKED_UP = 299,                   //Weapons picked up
			STAT_TEXTS_RECEIVED = 300,                  //Texts received
			STAT_CALLS_MADE_FROM_PHONE = 301,               //Calls made from phone
			STAT_CALLS_RECEIVED_ON_PHONE = 302,             //Calls received on phone
			STAT_PROSTITUTE_VISITS = 303,                   //Prostitute visits
			STAT_TRAMPS_GIVEN_MONEY_TO = 304,               //Tramps given money to
			STAT_EMAILS_SENT = 305,                     //Emails sent
			STAT_MEALS_EATEN = 306,                     //Meals eaten
			STAT_HOTDOGS_EATEN = 307,                   //Hotdogs eaten
			STAT_BURGERS_EATEN = 308,                   //Burgers eaten
			STAT_NUTS_EATEN = 309,                      //Nuts eaten
			STAT_BINOCULARS_USED = 310,                 //Binoculars used
			STAT_PLAYER_DIED_BY_MELEE = 311,                //Player died by melee
			STAT_PLAYER_SHOT_TO_DEATH = 312,                //Player shot to death
			STAT_PLAYER_WAS_BLOWN_UP = 313,                 //Player was blown up
			STAT_PLAYER_WAS_ROADKILL = 314,                 //Player was roadkill
			STAT_SCORED_WITH_GIRL = 315,                //Scored with girl
			STAT_POOL_WINS = 316,                       //Pool wins
			STAT_POOL_DEFEATS = 317,                    //Pool defeats
			STAT_POOL_CLEARANCES_FROM_BREAK = 318,              //Pool clearances from break
			STAT_DARTS_WINS = 319,                      //Darts wins
			STAT_DARTS_DEFEATS = 320,                   //Darts defeats
			STAT_DARTS_180S_HIT = 321,                  //Darts 180's hit
			STAT_DARTS_BULLSEYE = 322,                  //Darts bullseye
			STAT_DARTS_SHORTEST_CHECK_OUT = 323,            //Darts shortest check out
			STAT_BOWLING_HIGH_SCORE = 324,                  //Bowling high score
			STAT_BOWLING_WINS = 325,                    //Bowling wins
			STAT_BOWLING_DRAWS = 326,                   //Bowling draws
			STAT_BOWLING_DEFEATS = 327,                 //Bowling defeats
			STAT_BOWLING_SPARES = 328,                  //Bowling spares
			STAT_BOWLING_PERFECTS = 329,                //Bowling perfects
			STAT_BOWLING_STRIKES = 330,                 //Bowling strikes
			STAT_NUMBER_OF_RACES_LOST = 331,                //Number of races lost
			STAT_NUMBER_OF_RACES_WON = 332,                 //Number of races won
			STAT_SOUTH_BROKER_WINS = 333,                   //South Broker wins
			STAT_SOUTH_BROKER_RACES = 334,                  //South Broker races
			STAT_AIRPORT_RUN_WINS = 335,                //Airport Run wins
			STAT_AIRPORT_RUN_RACES = 336,                   //Airport Run races
			STAT_DUKES_BOULEVARD_WINS = 337,                //Dukes Boulevard wins
			STAT_DUKES_BOULEVARD_RACES = 338,               //Dukes Boulevard races
			STAT_SOUTH_ALGONQUIN_WINS = 339,                //South Algonquin wins
			STAT_SOUTH_ALGONQUIN_RACES = 340,               //South Algonquin races
			STAT_STAR_JUNCTION_WINS = 341,                  //Star Junction wins
			STAT_STAR_JUNCTION_RACES = 342,                 //Star Junction races
			STAT_ROAD_TO_BOHAN_WINS = 343,                  //Road to Bohan wins
			STAT_ROAD_TO_BOHAN_RACES = 344,                 //Road to Bohan races
			STAT_NORTH_ALDERNEY_WINS = 345,                 //North Alderney wins
			STAT_NORTH_ALDERNEY_RACES = 346,                //North Alderney races
			STAT_ELEVATED_WINS = 347,                   //Elevated wins
			STAT_ELEVATED_RACES = 348,                  //Elevated races
			STAT_SOUTH_ALDERNEY_WINS = 349,                 //South Alderney wins
			STAT_SOUTH_ALDERNEY_RACES = 350,                //South Alderney races
			STAT_QUB3D_HIGH_SCORE = 351,                //QUB3D high score
			STAT_BOATING_DESTINATIONS = 352,                //Boating destinations
			STAT_HELI_RIDE_DESTINATIONS = 353,              //Heli ride destinations
			STAT_ACTIVITIES_WITH_ROMAN = 354,               //Activities with Roman
			STAT_ACTIVITIES_WITH_JACOB = 355,               //Activities with Jacob
			STAT_ACTIVITIES_WITH_BRUCIE = 356,              //Activities with Brucie
			STAT_ACTIVITIES_WITH_DWAYNE = 357,              //Activities with Dwayne
			STAT_ACTIVITIES_WITH_PACKIE = 358,              //Activities with Packie
			STAT_VIGILANTE_LEVELS_DONE = 359,               //Vigilante levels done
			STAT_MOST_WANTED_COMPLETED = 360,               //Most wanted completed
			STAT_PIGEONS_EXTERMINATED = 361,                //Pigeons exterminated
			STAT_FIRST_AID_COLLECTED = 362,                 //First aid collected
			STAT_ISLANDS_UNLOCKED = 363,                //Islands unlocked
			STAT_TOTAL_DATES = 364,                     //Total dates
			STAT_SUCCESSFUL_DATES = 365,                //Successful dates
			STAT_BAD_DATES = 366,                       //Bad dates
			STAT_GIRLS_DUMPED = 367,                    //Girls dumped
			STAT_EMAILS_RECEIVED = 368,                 //Emails received
			STAT_PHOTOS_TAKEN = 369,                    //Photos taken
			STAT_MOCAP_CUTSCENES_SKIPPED = 370,             //Mocap cutscenes skipped
			STAT_MOCAP_CUTSCENES_WATCHED = 371,             //Mocap cutscenes watched
			STAT_CUTSCENES_SKIPPED = 372,                   //Cutscenes skipped
			STAT_CUTSCENES_WATCHED = 373,                   //Cutscenes watched
			STAT_SODA_DRUNK = 374,                      //Soda drunk
			STAT_KILLS_WITH_UNARMED = 375,                  //Kills with Unarmed
			STAT_KILLS_WITH_BASEBALL_BAT = 376,             //Kills with Baseball Bat
			STAT_KILLS_WITH_POOLCUE = 376,                  //Kills with Poolcue
			STAT_KILLS_WITH_KNIFE = 378,                //Kills with Knife
			STAT_KILLS_WITH_GRENADE = 379,                  //Kills with Grenade
			STAT_KILLS_WITH_MOLOTOV = 380,                  //Kills with Molotov
			STAT_KILLS_WITH_ROCKET = 381,                   //Kills with Rocket
			STAT_KILLS_WITH_PISTOL = 382,                   //Kills with Pistol
			STAT_KILLS_WITH_COMBAT_PISTOL = 383,            //Kills with Combat Pistol
			STAT_KILLS_WITH_PUMP_SHOTGUN = 384,             //Kills with Pump Shotgun
			STAT_KILLS_WITH_COMBAT_SHOTGUN = 385,               //Kills with Combat Shotgun
			STAT_KILLS_WITH_MICRO_SMG = 386,                //Kills with Micro-SMG
			STAT_KILLS_WITH_SMG = 387,                  //Kills with SMG
			STAT_KILLS_WITH_ASSAULT_RIFLE = 388,            //Kills with Assault Rifle
			STAT_KILLS_WITH_CARBINE_RIFLE = 389,            //Kills with Carbine Rifle
			STAT_KILLS_WITH_COMBAT_SNIPER = 390,            //Kills with Combat Sniper
			STAT_KILLS_WITH_SNIPER_RIFLE = 391,             //Kills with Sniper Rifle
			STAT_KILLS_WITH_RPG = 392,                  //Kills with RPG
			STAT_KILLS_WITH_FLAME_THROWER = 393,            //Kills with Flame Thrower
			STAT_KILLS_WITH_MINIGUN = 394,                  //Kills with Minigun
			STAT_KILLS_WITH_EPISODIC_1 = 395,               //Kills with Episodic 1
			STAT_KILLS_WITH_EPISODIC_2 = 396,               //Kills with Episodic 2
			STAT_KILLS_WITH_EPISODIC_3 = 397,               //Kills with Episodic 3
			STAT_KILLS_WITH_EPISODIC_4 = 398,               //Kills with Episodic 4
			STAT_KILLS_WITH_EPISODIC_5 = 399,               //Kills with Episodic 5
			STAT_KILLS_WITH_EPISODIC_6 = 400,               //Kills with Episodic 6
			STAT_KILLS_WITH_EPISODIC_7 = 401,               //Kills with Episodic 7
			STAT_KILLS_WITH_EPISODIC_8 = 402,               //Kills with Episodic 8
			STAT_KILLS_WITH_EPISODIC_9 = 403,               //Kills with Episodic 9
			STAT_KILLS_WITH_EPISODIC_10 = 404,              //Kills with Episodic 10
			STAT_KILLS_WITH_EPISODIC_11 = 405,              //Kills with Episodic 11
			STAT_KILLS_WITH_EPISODIC_12 = 406,              //Kills with Episodic 12
			STAT_KILLS_WITH_EPISODIC_13 = 407,              //Kills with Episodic 13
			STAT_KILLS_WITH_EPISODIC_14 = 408,              //Kills with Episodic 14
			STAT_KILLS_WITH_EPISODIC_15 = 409,              //Kills with Episodic 15
			STAT_KILLS_WITH_EPISODIC_16 = 410,              //Kills with Episodic 16
			STAT_KILLS_WITH_EPISODIC_17 = 411,              //Kills with Episodic 17
			STAT_KILLS_WITH_EPISODIC_18 = 412,              //Kills with Episodic 18
			STAT_KILLS_WITH_EPISODIC_19 = 413,              //Kills with Episodic 19
			STAT_KILLS_WITH_EPISODIC_20 = 414,              //Kills with Episodic 20
			STAT_KILLS_WITH_EPISODIC_21 = 415,              //Kills with Episodic 21
			STAT_KILLS_WITH_EPISODIC_22 = 416,              //Kills with Episodic 22
			STAT_KILLS_WITH_EPISODIC_23 = 417,              //Kills with Episodic 23
			STAT_KILLS_WITH_EPISODIC_24 = 418,              //Kills with Episodic 24
			STAT_TIMES_BUSTED = 419,                    //Times busted
			STAT_SAVES_MADE = 420,                      //Saves made
			STAT_TOTAL_LEGITIMATE_KILLS = 421,              //Total legitimate kills
			STAT_FLYING_SKILL = 422,                    //Flying skill
			STAT_PROGRESS_WITH_DENISE = 423,                //Progress with Denise
			STAT_PROGRESS_WITH_MICHELLE = 424,              //Progress with Michelle
			STAT_PROGRESS_WITH_HELENA = 425,                //Progress with Helena
			STAT_PROGRESS_WITH_BARBARA = 426,               //Progress with Barbara
			STAT_PROGRESS_WITH_KATIE = 427,                 //Progress with Katie
			STAT_PROGRESS_WITH_MILLIE = 428,                //Progress with Millie
			STAT_PIMPING_LEVEL = 429,                   //Pimping level
			STAT_RESPECT_MISSION = 430,                 //Respect Mission
			STAT_RESPECT_MISSION_TOTAL = 431,               //Respect Mission Total
			STAT_KILLS_SINCE_LAST_CHECKPOINT = 432,             //Kills since last checkpoint
			STAT_TOTAL_MISSIONS = 433,                  //Total missions
			STAT_ENERGY = 434,                      //Energy
			STAT_ARMOUR = 435,                      //Armour
			STAT_DRIVING_SKILL = 436,                   //Driving skill
			STAT_BIKE_SKILL = 437,                      //Bike skill
			STAT_LUCK = 438,                        //Luck
			STAT_CYCLE_SKILL = 439,                     //Cycle skill
			STAT_UNDERWATER_BREATH_STAMINA = 440,               //Underwater breath stamina
			STAT_CALORIES = 441,                    //Calories
			STAT_PEOPLE_SAVED_IN_AN_AMBULANCE = 442,            //People saved in an Ambulance
			STAT_CRIMINALS_KILLED_ON_VIGILANTE_MISSION = 443,       //Criminals killed on Vigilante Mission
			STAT_HIGHEST_PARAMEDIC_MISSION_LEVEL = 444,         //Highest Paramedic Mission level
			STAT_HIGHEST_FIREFIGHTER_MISSION_LEVEL = 445,           //Highest Firefighter Mission level
			STAT_TOTAL_FIRES_EXTINGUISHED = 446,            //Total fires extinguished
			STAT_KGS_OF_EXPLOSIVES_USED = 447,              //Kgs of explosives used
			STAT_NUMBER_OF_POLICE_BRIBES = 448,             //Number of Police bribes
			STAT_FIRES_STARTED_INT = 449,                   //Fires started
			STAT_HIGHEST_NUMBER_OF_PEDS_KILLED_IN_ONE_SPREE = 450,              //Highest number of peds killed in one spree
			STAT_HIGHEST_NUMBER_OF_COPS_KILLED_IN_ONE_SPREE = 451,              //Highest number of cops killed in one spree
			STAT_HIGHEST_NUMBER_OF_VEHICLES_DESTROYED_IN_ONE_SPREE = 452,           //Highest number of vehicles destroyed in one spree
			STAT_HIGHEST_NUMBER_OF_COP_CARS_DESTROYED_IN_ONE_SPREE = 453,           //Highest number of cop cars destroyed in one spree
			STAT_HIGHEST_NUMBER_OF_PED_KILLS_ON_SPREE = 454,                //Highest number of ped kills on spree
			STAT_HIGHEST_NUMBER_OF_POLICE_KILLS_ON_SPREE = 455,             //Highest number of police kills on spree
			STAT_HIGHEST_NUMBER_OF_CIVILIAN_VEHICLES_DESTROYED_ON_SPREE = 456,      //Highest number of civilian vehicles destroyed on spree
			STAT_HIGHEST_NUMBER_OF_COP_VEHICLES_DESTROYED_ON_SPREE = 457,           //Highest number of cop vehicles destroyed on spree
			STAT_HIGHEST_NUMBER_OF_TANKS_DESTROYED_ON_SPREE = 458,              //Highest number of tanks destroyed on spree
			STAT_RAMPAGES_ATTEMPTED = 459,                  //Rampages attempted
			STAT_RAMPAGES_PASSED = 460,                 //Rampages passed
			STAT_PEOPLE_WASTED_BY_OTHERS = 461,             //People wasted by others
			STAT_NUMBER_OF_VEHICLES_IMPORTED = 462,             //Number of vehicles imported
			STAT_GANG_MEMBERS_RECRUITED = 463,              //Gang members recruited
			STAT_ENEMY_GANG_MEMBERS_KILLED = 464,               //Enemy gang members killed
			STAT_FRIENDLY_GANG_MEMBERS_KILLED = 465,            //Friendly gang members killed
			STAT_RECRUITED_GANG_MEMBERS_KILLED = 466,           //Recruited gang members killed
			STAT_TIME_SPENT_LOOKING_THROUGH_TELESCOPE = 467,        //Time spent looking through telescope
			STAT_PLANES_EXPLODED = 468,                 //Planes exploded
			STAT_NUMBER_OF_EXOTIC_EXPORTS_DONE = 469,           //Number of Exotic Exports done
			STAT_ADDICTION_LEVEL = 473,                 //Addiction level
			STAT_FAVORITE_RADIO_STATION = 474,              //Favorite radio station
			STAT_LEAST_FAVORITE_STATION = 475,              //Least favorite station
			STAT_FAVORITE_TRANSPORT = 476,                  //Favorite transport
			STAT_FAVORITE_CAR = 477,                    //Favorite car
			STAT_FAVORITE_BIKE = 478,                   //Favorite bike
			STAT_FAVORITE_BOAT = 479,                   //Favorite boat
			STAT_FAVORITE_HELICOPTER = 480,                 //Favorite helicopter
			STAT_MILES_TRAVELLED = 481,                 //Miles travelled
			STAT_PLAYER_IMAGE = 482,                    //Player image
			STAT_FAVORITE_CAR_COLOR = 483,                  //Favorite car color
			STAT_TOP_VEHICLE_SPEED = 484,                   //Top Vehicle Speed
			STAT_FAVORITE_ACTIVITY = 486,                   //Favorite activity
			STAT_NIKO_AND_ROMAN_HANGOUT = 487,              //Niko and Roman hangout
			STAT_NIKO_AND_JACOB_HANGOUT = 488,              //Niko and Jacob hangout
			STAT_NIKO_AND_BRUCIE_HANGOUT = 489,             //Niko and Brucie hangout
			STAT_NIKO_AND_DWAYNE_HANGOUT = 490,             //Niko and Dwayne hangout
			STAT_NIKO_AND_PACKIE_HANGOUT = 491,             //Niko and Packie hangout
			STAT_FAVORITE_SHOP = 492,                   //Favorite shop
			STAT_FAVORITE_INTERNET_SITE = 493,              //Favorite internet site
			STAT_LAST_MISSION_NAME = 494,                   //Last mission name
			STAT_VEHICLES_BLOWN_UP = 500,                   //Vehicles blown up
			STAT_HEALTH = 501,                      //Health5
			STAT_GANG_MEMBER_COUNT = 502,                   //Gang member count
			COUNT
		};

		public enum class ePedRace
		{
			// Needs to be tested and verified
			PED_RACE_UNIVERSAL = 1, // uni
			PED_RACE_WHITE,     // whi
			PED_RACE_BLACK,     // bla
			PED_RACE_CHINESE,       // chi
			PED_RACE_LATINO,    // lat
			PED_RACE_ARABIC,    // ara
			PED_RACE_BAL,       // bal      wth is this?
			PED_RACE_JAMAICAN,      // jam      guessed!
			PED_RACE_KOREAN,    // kor
			PED_RACE_ITALIAN,       // ita
			PED_RACE_PAKISTANI,     // pak      another guess!
		};

		public enum class eVehicleDoor
		{
			VEHICLE_DOOR_LEFT_FRONT,
			VEHICLE_DOOR_RIGHT_FRONT,
			VEHICLE_DOOR_LEFT_REAR,
			VEHICLE_DOOR_RIGHT_REAR,
			VEHICLE_DOOR_HOOD,
			VEHICLE_DOOR_TRUNK,
		};

		public enum class eVehicleLights
		{
			VEHICLE_LIGHTS_0,
			VEHICLE_LIGHTS_1,
			VEHICLE_LIGHTS_2,
		};

		/// <summary>The values of IVVehicle.DoorLock and the LOCK_CAR_DOORS native.</summary>
		public enum class eVehicleDoorLock
		{
			VEHICLE_DOOR_LOCK_0,
			VEHICLE_DOOR_UNLOCKED,
			VEHICLE_DOOR_LOCKED,
			/// <summary>Can only be opened from inside.</summary>
			VEHICLE_DOOR_LOCK_3,
			VEHICLE_DOOR_LOCKED_BOTH_SIDES,
		};

		public enum class eBlipType
		{
			BLIP_TYPE_CAR = 1,
			BLIP_TYPE_CHAR = 2,         // ENEMY
			BLIP_TYPE_OBJECT = 3,
			BLIP_TYPE_COORD = 4,
			BLIP_TYPE_CONTACT = 5,      // FRIEND
			BLIP_TYPE_PICKUP = 6,
			BLIP_TYPE_UNKNOWN = 7,
			BLIP_TYPE_PICKUP_2 = 8,
			// not complete
		};

		public enum class eLanguage
		{
			LANGUAGE_AMERICAN,
			LANGUAGE_FRENCH,
			LANGUAGE_GERMAN,
			LANGUAGE_ITALIAN,
			LANGUAGE_SPANISH,
			LANGUAGE_RUSSIAN
		};

		public enum class eRadioStation
		{
			RADIO_VIBE,         	// THE_VIBE         	THE VIBE 98.8
			RADIO_LIBERTY_ROCK,     // LIBERTY_ROCK     	LRR 97.8 LIBERTY ROCK RADIO
			RADIO_JAZZ,       		// JAZZ_NATION      	JAZZ NATION RADIO 108.5
			RADIO_MASSIVE,     		// BOBBY_KONDERS   		MASSIVE B
			RADIO_K109,         	// K109_THE_STUDIO 		K 109 THE STUDIO
			RADIO_WKTT,         	// WKTT         		WKTT RADIO
			RADIO_LCHC,         	// HARDCORE         	LCHC (WHERE HARDCORE LIVES)
			RADIO_JOURNEY,      	// CLASSICAL_AMBIENT    THE JOURNEY
			RADIO_FUSION,       	// FUSION_FM        	FUSION FM
			RADIO_BEAT,         	// BEAT_95          	THE BEAT 102.7
			RADIO_BROKER,       	// DANCE_ROCK       	RADIO BROKER
			RADIO_VLADIVOSTOK,      // VLADIVOSTOK      	VLADIVOSTOK FM
			RADIO_PLR,          	// PLR          		PLR - PUBLIC LIBERTY RADIO
			RADIO_SAN_JUAN_SOUNDS,  // SAN_JUAN_SOUNDS      SAN JUAN SOUNDS
			RADIO_ELECTRO,      	// DANCE_MIX        	ELECTRO-CHOC
			RADIO_CLASSICS,     	// NY_CLASSICS      	THE CLASSICS 104.1
			RADIO_IF99,         	// AFRO_BEAT        	IF 99 - INTERNATIONAL FUNK
			RADIO_TUFF,         	// BABYLON          	TUFF GONG
			RADIO_MP3,          	// INDEPENDENT      	INPEDENDENCE FM
			RADIO_INTEGRITY     	// INTEGRITY        	INTEGRITY 2.0*
		};

		public enum class eAnimationFlags
		{
			ANIMATION_FLAG_NONE = 0,
			ANIMATION_FLAG_UNKNOWN01 = 1,
			ANIMATION_FLAG_UNKNOWN02 = 2,
			ANIMATION_FLAG_UNKNOWN03 = 4,
			ANIMATION_FLAG_UNKNOWN04 = 8,
			ANIMATION_FLAG_UNKNOWN05 = 0x10,//loop
			ANIMATION_FLAG_UNKNOWN06 = 0x20,
			ANIMATION_FLAG_UNKNOWN07 = 0x40,
			ANIMATION_FLAG_UNKNOWN08 = 0x80,
			ANIMATION_FLAG_UNKNOWN09 = 0x100,
			ANIMATION_FLAG_UNKNOWN10 = 0x200,
			ANIMATION_FLAG_UNKNOWN11 = 0x400,
			ANIMATION_FLAG_UNKNOWN12 = 0x800
		};

		public enum class eBlipColor
		{
			BLIP_COLOR_WHITE,
			BLIP_COLOR_DARK_RED,
			BLIP_COLOR_DARK_GREEN,
			BLIP_COLOR_CYAN,
			BLIP_COLOR_GREY,
			BLIP_COLOR_YELLOW,
			BLIP_COLOR_ORANGE,
			BLIP_COLOR_PURPLE,
			BLIP_COLOR_GREEN,
			BLIP_COLOR_RED,
			BLIP_COLOR_LIGHT_RED,
			BLIP_COLOR_LIGHT_ORANGE,
			BLIP_COLOR_DARK_TURQUOISE,
			BLIP_COLOR_TURQUOISE,
			BLIP_COLOR_LIGHT_YELLOW
		};

		public enum class ePlayerColor
		{
			PLAYER_COLOR_BLACK,
			PLAYER_COLOR_ORANGE,
			PLAYER_COLOR_PURPLE,
			PLAYER_COLOR_GREEN,
			PLAYER_COLOR_RED,
			PLAYER_COLOR_YELLOW,
			PLAYER_COLOR_BLUE,
			PLAYER_COLOR_HOT_PINK,
			PLAYER_COLOR_TAN,
			PLAYER_COLOR_DARK_GREEN,
			PLAYER_COLOR_DARK_BLUE,
			PLAYER_COLOR_PINK,
			PLAYER_COLOR_LIGHT_BLUE,
			PLAYER_COLOR_OLIVE_GREEN,
			PLAYER_COLOR_LIGHT_GREEN,
			PLAYER_COLOR_GRAY,
			PLAYER_COLOR_BROWN
		};

		public enum class eBlipDisplay
		{
			BLIP_DISPLAY_ARROW_AND_MAP = 4,
			BLIP_DISPLAY_ARROW_ONLY = 1,
			BLIP_DISPLAY_HIDDEN = 0,
			BLIP_DISPLAY_MAP_ONLY = 2
		};

		public enum class eBone
		{
			BONE_EXTRA1 = 0xB064,
			BONE_EXTRA2 = 0xB065,
			BONE_EXTRA3 = 0xB066,
			BONE_FACE_CENTRAL_JAW_JOINT_A = 0x7916,
			BONE_FACE_CENTRAL_LOW_LID_JOINT = 0x78FA,
			BONE_FACE_LEFT_BROW_JOINT_A = 0x78F7,
			BONE_FACE_LEFT_BROW_JOINT_B = 0x78F8,
			BONE_FACE_LEFT_CHEEK_JOINT = 0x78FB,
			BONE_FACE_LEFT_CORNER_JOINT_A = 0x7903,
			BONE_FACE_LEFT_CORNER_JOINT_B = 0x79F4,
			BONE_FACE_LEFT_EYE_JOINT = 0x78FC,
			BONE_FACE_LEFT_JAW_JOINT_A = 0x7904,
			BONE_FACE_LEFT_JAW_JOINT_B = 0x7905,
			BONE_FACE_LEFT_LID_JOINT = 0x78F9,
			BONE_FACE_LEFT_LIP_UP_JOINT_A = 0x7906,
			BONE_FACE_RIGHT_BROW_JOINT_A = 0x7907,
			BONE_FACE_RIGHT_BROW_JOINT_B = 0x7908,
			BONE_FACE_RIGHT_CHEEK_JOINT = 0x790A,
			BONE_FACE_RIGHT_CORNER_JOINT_A = 0x790C,
			BONE_FACE_RIGHT_CORNER_JOINT_B = 0x79F3,
			BONE_FACE_RIGHT_EYE_JOINT = 0x790B,
			BONE_FACE_RIGHT_JAW_JOINT_A = 0x7913,
			BONE_FACE_RIGHT_JAW_JOINT_B = 0x7914,
			BONE_FACE_RIGHT_LID_JOINT = 0x7909,
			BONE_FACE_RIGHT_LIP_UP_JOINT_A = 0x7915,
			BONE_HD_FACE_CENTRAL_BROW = 0x7F94,
			BONE_HD_FACE_CENTRAL_JAW = 0x7F9B,
			BONE_HD_FACE_CENTRAL_JAW_JOINT = 0xA913,
			BONE_HD_FACE_CENTRAL_JAW_POINT = 0xC944,
			BONE_HD_FACE_FOREHEAD = 0xA8F6,
			BONE_HD_FACE_LEFT_BROW = 0x7F9A,
			BONE_HD_FACE_LEFT_BROW_JOINT_A = 0xA905,
			BONE_HD_FACE_LEFT_BROW_JOINT_B = 0xA917,
			BONE_HD_FACE_LEFT_EYEBALL = 0x7F98,
			BONE_HD_FACE_LEFT_EYE_JOINT = 0xA8F7,
			BONE_HD_FACE_LEFT_EYELID = 0x7F99,
			BONE_HD_FACE_LEFT_LIP_CORNER_JOINT = 0xA8F9,
			BONE_HD_FACE_LEFT_LOW_CHEEK_JOINT = 0xA8FA,
			BONE_HD_FACE_LEFT_LOWER_LID_JOINT = 0xA903,
			BONE_HD_FACE_LEFT_LOWER_LIP = 0x7FA7,
			BONE_HD_FACE_LEFT_LOWER_LIP_JOINT = 0xA915,
			BONE_HD_FACE_LEFT_LOWER_LIP_POINT = 0xC948,
			BONE_HD_FACE_LEFT_MOUTH_CORNER = 0x7FA5,
			BONE_HD_FACE_LEFT_UPPER_CHEEK_JOINT = 0xA8F8,
			BONE_HD_FACE_LEFT_UPPER_LID_JOINT = 0xA8FC,
			BONE_HD_FACE_LEFT_UPPER_LIP = 0x7F9D,
			BONE_HD_FACE_LEFT_UPPER_LIP_JOINT = 0xA8FB,
			BONE_HD_FACE_LEFT_UPPER_LIP_POINT = 0xC946,
			BONE_HD_FACE_RIGHT_BROW = 0x7F95,
			BONE_HD_FACE_RIGHT_BROW_JOINT_A = 0xA904,
			BONE_HD_FACE_RIGHT_BROW_JOINT_B = 0xA908,
			BONE_HD_FACE_RIGHT_EYEBALL = 0x7F97,
			BONE_HD_FACE_RIGHT_EYE_JOINT = 0xA916,
			BONE_HD_FACE_RIGHT_EYELID = 0x7F96,
			BONE_HD_FACE_RIGHT_LIP_CORNER_JOINT = 0xA90B,
			BONE_HD_FACE_RIGHT_LOW_CHEEK_JOINT = 0xA90C,
			BONE_HD_FACE_RIGHT_LOWER_LID_JOINT = 0xA907,
			BONE_HD_FACE_RIGHT_LOWER_LIP = 0x7FA6,
			BONE_HD_FACE_RIGHT_LOWER_LIP_JOINT = 0xA914,
			BONE_HD_FACE_RIGHT_LOWER_LIP_POINT = 0xC947,
			BONE_HD_FACE_RIGHT_MOUTH_CORNER = 0x7FA4,
			BONE_HD_FACE_RIGHT_UPPER_CHEEK_JOINT = 0xA909,
			BONE_HD_FACE_RIGHT_UPPER_LID_JOINT = 0xA906,
			BONE_HD_FACE_RIGHT_UPPER_LIP = 0x7F9C,
			BONE_HD_FACE_RIGHT_UPPER_LIP_JOINT = 0xA90A,
			BONE_HD_FACE_RIGHT_UPPER_LIP_POINT = 0xC945,
			BONE_HD_FACE_TOGUE_JOINT_A = 0xA8F5,
			BONE_HD_FACE_TOGUE_JOINT_B = 0xA8F4,
			BONE_HEAD = 0x4B5,
			BONE_LEFT_ARM_ROLL = 0x3DF1,
			BONE_LEFT_CALF = 0x1A3,
			BONE_LEFT_CALF_ROLL = 0x38B0,
			BONE_LEFT_CLAVICLE = 0x4C0,
			BONE_LEFT_FINGER0 = 0x35D0,
			BONE_LEFT_FINGER01 = 0x35D1,
			BONE_LEFT_FINGER02 = 0x35D2,
			BONE_LEFT_FINGER1 = 0x35D3,
			BONE_LEFT_FINGER11 = 0x35D4,
			BONE_LEFT_FINGER12 = 0x35D5,
			BONE_LEFT_FINGER2 = 0x35D6,
			BONE_LEFT_FINGER21 = 0x35D7,
			BONE_LEFT_FINGER22 = 0x35D8,
			BONE_LEFT_FINGER3 = 0x35D9,
			BONE_LEFT_FINGER31 = 0x35E0,
			BONE_LEFT_FINGER32 = 0x35E1,
			BONE_LEFT_FINGER4 = 0x35E2,
			BONE_LEFT_FINGER41 = 0x35E3,
			BONE_LEFT_FINGER42 = 0x35E4,
			BONE_LEFT_FOOT = 420,
			BONE_LEFT_FOREARM = 0x4C2,
			BONE_LEFT_FOREARM_TWIST = 0x38A1,
			BONE_LEFT_FOREARM_TWIST1 = 0x38A2,
			BONE_LEFT_HAND = 0x4C3,
			BONE_LEFT_THIGH = 0x1A2,
			BONE_LEFT_TOE = 0x1A5,
			BONE_LEFT_UPPERARM = 0x4C1,
			BONE_LEFT_UPPERARM_ROLL = 0x38A0,
			BONE_NECK = 0x4B4,
			BONE_NECK_ROLL = 0x37A0,
			BONE_PELVIS = 0x1A1,
			BONE_RIGHT_ARM_ROLL = 0x3E01,
			BONE_RIGHT_CALF = 0x1A8,
			BONE_RIGHT_CALF_ROLL = 0x39B0,
			BONE_RIGHT_CLAVICLE = 0x4C7,
			BONE_RIGHT_FINGER0 = 0x35B0,
			BONE_RIGHT_FINGER01 = 0x35B1,
			BONE_RIGHT_FINGER02 = 0x35B2,
			BONE_RIGHT_FINGER1 = 0x35B3,
			BONE_RIGHT_FINGER11 = 0x35B4,
			BONE_RIGHT_FINGER12 = 0x35B5,
			BONE_RIGHT_FINGER2 = 0x35B6,
			BONE_RIGHT_FINGER21 = 0x35B7,
			BONE_RIGHT_FINGER22 = 0x35B8,
			BONE_RIGHT_FINGER3 = 0x35B9,
			BONE_RIGHT_FINGER31 = 0x35C0,
			BONE_RIGHT_FINGER32 = 0x35C1,
			BONE_RIGHT_FINGER4 = 0x35C2,
			BONE_RIGHT_FINGER41 = 0x35C3,
			BONE_RIGHT_FINGER42 = 0x35C4,
			BONE_RIGHT_FOOT = 0x1A9,
			BONE_RIGHT_FOREARM = 0x4C9,
			BONE_RIGHT_FOREARM_TWIST = 0x39A1,
			BONE_RIGHT_FOREARM_TWIST1 = 0x39A2,
			BONE_RIGHT_HAND = 0x4D0,
			BONE_RIGHT_THIGH = 0x1A7,
			BONE_RIGHT_TOE = 0x4B0,
			BONE_RIGHT_UPPERARM = 0x4C8,
			BONE_RIGHT_UPPERARM_ROLL = 0x39A0,
			BONE_ROOT = 0,
			BONE_SPINE = 0x4B2,
			BONE_SPINE1 = 0x4B3,
			BONE_SPINE2 = 0x36A0,
			BONE_SPINE3 = 0x36A1,
			BONE_UNKNOWN = -1
		};

		/// <summary>The same values as in eVehicleDoorLock, which has all of them. Use that one in new scripts.</summary>
		public enum class eDoorLock
		{
			DOOR_LOCK_CAN_OPEN_FROM_INSIDE = 3,
			DOOR_LOCK_IMPOSSIBLE_TO_OPEN = 4,
			DOOR_LOCK_NONE = 0
		};

		public enum class eDrivingStyle // check
		{
			DRIVING_STYLE_NORMAL,
			DRIVING_STYLE_IGNORE_LIGHTS_AND_LANES,
			DRIVING_STYLE_IGNORE_STREETS,
			DRIVING_STYLE_IGNORE_LIGHTS
		};

		public enum class eGameKey
		{
			GAME_KEY_ACTION = 0x17,
			GAME_KEY_AIM = 0x57,
			GAME_KEY_ATTACK = 4,
			GAME_KEY_CROUCH = 20,
			GAME_KEY_ENTER_CAR = 3,
			GAME_KEY_ESC = 0x3D,
			GAME_KEY_JUMP = 2,
			GAME_KEY_LAST_WEAPON = 9,
			GAME_KEY_LOOK_BEHIND = 7,
			GAME_KEY_MOVE_BACKWARD = 0x443,
			GAME_KEY_MOVE_FORWARD = 0x442,
			GAME_KEY_MOVE_LEFT = 0x444,
			GAME_KEY_MOVE_RIGHT = 0x445,
			GAME_KEY_NAV_BACK = 0x4E,
			GAME_KEY_NAV_DOWN = 0x40,
			GAME_KEY_NAV_ENTER = 0x4D,
			GAME_KEY_NAV_LEAVE = 0x4C,
			GAME_KEY_NAV_LEFT = 0x42,
			GAME_KEY_NAV_RIGHT = 0x43,
			GAME_KEY_NAV_UP = 0x41,
			GAME_KEY_NEXT_WEAPON = 8,
			GAME_KEY_PHONE = 0x15,
			GAME_KEY_RADAR_ZOOM = 0x56,
			GAME_KEY_RELOAD = 0x1D,
			GAME_KEY_SEEK_COVER = 0x1C,
			GAME_KEY_SOUND_HORN = 0x36,
			GAME_KEY_SPRINT = 1
		};

		public enum class eGameKeyDirection
		{
			GAME_KEY_DIRECTION_BACKWARDS = 2,
			GAME_KEY_DIRECTION_BACKWARDS_LEFT = 6,
			GAME_KEY_DIRECTION_BACKWARDS_RIGHT = 10,
			GAME_KEY_DIRECTION_FORWARD = 1,
			GAME_KEY_DIRECTION_FORWARD_LEFT = 5,
			GAME_KEY_DIRECTION_FORWARD_RIGHT = 9,
			GAME_KEY_DIRECTION_LEFT = 4,
			GAME_KEY_DIRECTION_NONE = 0,
			GAME_KEY_DIRECTION_RIGHT = 8
		};

		public enum class eGameMode
		{
			GAME_MODE_SINGLE_PLAYER = -1,

			GAME_MODE_DEATHMATCH = 0,
			GAME_MODE_TEAM_DEATHMATCH = 1,
			GAME_MODE_MAFIYA_WORK = 2,
			GAME_MODE_TEAM_MAFIYA_WORK = 3,
			GAME_MODE_TEAM_CAR_JACK_CITY = 4,
			GAME_MODE_CAR_JACK_CITY = 5,
			GAME_MODE_RACE = 6,
			GAME_MODE_GTA_RACE = 7,
			GAME_MODE_PARTY_MODE = 8,
			GAME_MODE_UNKNOWN_9 = 9,
			GAME_MODE_COPS_AND_CROOKS = 10,
			GAME_MODE_UNKNOWN_11 = 11,
			GAME_MODE_TURF_WAR = 12,
			GAME_MODE_DEAL_BREAKER = 13,
			GAME_MODE_HANGMANS_NOOSE = 14,
			GAME_MODE_BOMB_DA_BASE_II = 15,

			GAME_MODE_FREE_MODE = 16,

			// TBoGT
			GAME_MODE_TBOGT_DEATHMATCH = 26,
			GAME_MODE_TBOGT_TEAM_DEATHMATCH = 27,
			GAME_MODE_TBOGT_RACE = 28,
			GAME_MODE_TBOGT_GTA_RACE = 29,

			// TLaD
			GAME_MODE_TLAD_DEATHMATCH = 24,
			GAME_MODE_TLAD_TEAM_DEATHMATCH = 21,
			GAME_MODE_TLAD_RACE = 20,
			GAME_MODE_TLAD_CLUB_BUSINESS = 19,
			GAME_MODE_TLAD_LONE_WOLF_BIKER = 23,
			GAME_MODE_TLAD_CHOPPER_VS_CHOPPER = 17,
			GAME_MODE_TLAD_WITNESS_PROTECTION = 18,
			GAME_MODE_TLAD_OWN_THE_CITY = 22
		};

		public enum class eTeamIndex
		{
			TEAM_INDEX_ORANGE = 0,
			TEAM_INDEX_PURPLE = 1,
			TEAM_INDEX_GREEN = 2,
			TEAM_INDEX_RED = 3,
			TEAM_INDEX_YELLOW = 4,
			TEAM_INDEX_BLUE = 5,
			TEAM_INDEX_PINK = 6,
			TEAM_INDEX_TAN = 7,
		};

		public enum class eGarageType
		{
			GARAGE_TYPE_UNKNOWN3 = 3,
			GARAGE_TYPE_UNKNOWN4 = 4,

			/// <summary>Misspelled, only here for existing scripts. Use GARAGE_TYPE_UNKNOWN3.</summary>
			[ObsoleteAttribute("Use GARAGE_TYPE_UNKNOWN3.")]
			GRAGE_TYPE_UNKNOWN3 = GARAGE_TYPE_UNKNOWN3,
			/// <summary>Misspelled, only here for existing scripts. Use GARAGE_TYPE_UNKNOWN4.</summary>
			[ObsoleteAttribute("Use GARAGE_TYPE_UNKNOWN4.")]
			GRAGE_TYPE_UNKNOWN4 = GARAGE_TYPE_UNKNOWN4
		};

		public enum class eGameType
		{
			GAME_TYPE_SINGLEPLAYER,
			GAME_TYPE_MULTIPLAYER_LAN,
			GAME_TYPE_MULTIPLAYER_LIVE,
			GAME_TYPE_MULTIPLAYER_LIVE_RANKED
		};

		public enum class ePedFlag // check it
		{
			PED_FLAG_NONE,
			PED_FLAG_BOWLING,
			PED_FLAG_POOL,
			PED_FLAG_BASKETBALL,
			PED_FLAG_DRIVESPOORCAR,
			PED_FLAG_DRIVESAVERAGECAR,
			PED_FLAG_DRIVESRICHCAR,
			PED_FLAG_DRIVESBIGCAR,
			PED_FLAG_DRIVESMOTORCYCLE,
			PED_FLAG_DRIVESBOAT,
			PED_FLAG_ONFOOT,
			PED_FLAG_ARGUE,
			PED_FLAG_SMOKER,
			PED_FLAG_PHONEUSER,
			PED_FLAG_BUYDRUGS,
			PED_FLAG_GIVEBUMMONEY,
			PED_FLAG_INSULTBUM,
			PED_FLAG_REPLYTOHO,
			PED_FLAG_TAKETAXI,
			PED_FLAG_WATCHFIGHT,
			PED_FLAG_LATE,
			PED_FLAG_SOFTJACK,
			PED_FLAG_MURDERSHAKEFIST,
			PED_FLAG_MURDERCALLPOLICE,
			PED_FLAG_MURDERRUNAWAY,
			PED_FLAG_MURDERATTACK,
			PED_FLAG_TAXIDRIVER,
			PED_FLAG_POLICEOFFICER,
			PED_FLAG_SWAT,
			PED_FLAG_FBI,
			PED_FLAG_DEA,
			PED_FLAG_CSI,
			PED_FLAG_PARAMEDIC,
			PED_FLAG_FIREMAN,
			PED_FLAG_PROSTITUTE,
			PED_FLAG_PIMP,
			PED_FLAG_BUM,
			PED_FLAG_CANCARRYWEAPONS,
			PED_FLAG_LIKESART,
			PED_FLAG_DISLIKESART,
			PED_FLAG_TOURIST,
			PED_FLAG_OFFICE,
			PED_FLAG_GARDENING,
			PED_FLAG_JEWISH,
			PED_FLAG_CRIMINAL
		};

		public enum class ePedType
		{
			PED_TYPE_CIV_MALE,
			PED_TYPE_CIV_FEMALE,
			PED_TYPE_COP,
			PED_TYPE_ALBANIAN_GANG,
			PED_TYPE_ANGELS_OF_DEATH,
			PED_TYPE_THE_LOST,
			PED_TYPE_ITALIAN_MAFIA,
			PED_TYPE_RUSSIAN_MOB,
			PED_TYPE_GANG_RUSSIAN_GANG,
			PED_TYPE_GANG_IRISH_GANG,
			PED_TYPE_GANG_JAMAICAN,
			PED_TYPE_GANG_AFRICAN_AMERICAN,
			PED_TYPE_GANG_KOREAN,
			PED_TYPE_GANG_CHINESE_JAPANESE,
			PED_TYPE_GANG_PUERTO_RICAN,
			PED_TYPE_DEALER,
			PED_TYPE_PARAMEDIC,
			PED_TYPE_FIREMAN,
			PED_TYPE_CRIMINAL,
			PED_TYPE_BUM,
			PED_TYPE_PROSTITUTE
		};

		public enum class ePickupType
		{
			PICKUP_TYPE_NONE = 0,
			PICKUP_TYPE_NULL = 1,		// Can't pickup, does not disappear
			PICKUP_TYPE_REGULAR = 2,	// Can pickup, disappears on pickup
			PICKUP_TYPE_PIGEON = 3,		// Can't pickup, disappears when shot <- TEST THIS
			PICKUP_TYPE_DROPPED_WEAPON = 5,
			/// <summary>
			/// The usual money drops. Dead peds drop money of this type. Stockade money drops seem to also use this type.
			/// </summary>
			PICKUP_TYPE_MONEY = 8,		// Can pickup, disappears on pickup
			/// <summary>
			/// Preplaced money? Fixed amount?
			/// </summary>
			PICKUP_TYPE_MONEY2 = 19,	// Can pickup, disappears on pickup
			PICKUP_TYPE_WEAPON = 22,
			PICKUP_TYPE_NETWORK = 23
		};

		public enum class ePickupModel : uint32_t
		{
			PICKUP_MODEL_HEALTH_KIT = 0x3fc62578,
			PICKUP_MODEL_ARMOUR = 0x972daa10,
			PICKUP_MODEL_BASEBALL_BAT = 0x68d19067,
			PICKUP_MODEL_POOL_CUE = 0x4e746e14,
			PICKUP_MODEL_KNIFE = 0x3dfebd8b,
			PICKUP_MODEL_GRENADE = 0x3b373591,
			PICKUP_MODEL_MOLOTOV = 0x88b44609,
			PICKUP_MODEL_RPG = 0x5603b9ec,
			PICKUP_MODEL_GLOCK = 0xf44c839d,
			PICKUP_MODEL_DESERT_EAGLE = 0x5caeb064,
			PICKUP_MODEL_SHOTGUN = 0x6e10d6c3,
			PICKUP_MODEL_BERETTA = 0xddb2b5ad,
			PICKUP_MODEL_UZI = 0xafd2e07b,
			PICKUP_MODEL_MP5 = 0x65daddfd,
			PICKUP_MODEL_AK47 = 0x1bdd0543,
			PICKUP_MODEL_M4 = 0x35855559,
			PICKUP_MODEL_RIFLE = 0x08762932,
			PICKUP_MODEL_M40A1 = 0x22c755b0
		};

		public enum class eRelationship
		{
			RELATIONSHIP_COMPANION,
			RELATIONSHIP_RESPECT,
			RELATIONSHIP_LIKE,
			RELATIONSHIP_NEUTRAL,
			RELATIONSHIP_DISLIKE,
			RELATIONSHIP_HATE
		};

		public enum class eRelationshipGroup
		{
			RELATIONSHIP_GROUP_PLAYER,
			RELATIONSHIP_GROUP_CIVILIAN_MALE,
			RELATIONSHIP_GROUP_CIVILIAN_FEMALE,
			RELATIONSHIP_GROUP_COP,
			RELATIONSHIP_GROUP_GANG_ALBANIAN,
			RELATIONSHIP_GROUP_GANG_BIKER1,
			RELATIONSHIP_GROUP_GANG_BIKER2,
			RELATIONSHIP_GROUP_GANG_ITALIAN,
			RELATIONSHIP_GROUP_GANG_RUSSIAN1,
			RELATIONSHIP_GROUP_GANG_RUSSIAN2,
			RELATIONSHIP_GROUP_GANG_IRISH,
			RELATIONSHIP_GROUP_GANG_JAMAICAN,
			RELATIONSHIP_GROUP_GANG_AFRICAN_AMERICAN,
			RELATIONSHIP_GROUP_GANG_KOREAN,
			RELATIONSHIP_GROUP_GANG_CHINESE_JAPANESE,
			RELATIONSHIP_GROUP_GANG_PUERTO_RICAN,
			RELATIONSHIP_GROUP_DEALER,
			RELATIONSHIP_GROUP_MEDIC,
			RELATIONSHIP_GROUP_FIREMAN,
			RELATIONSHIP_GROUP_CRIMINAL,
			RELATIONSHIP_GROUP_BUM,
			RELATIONSHIP_GROUP_PROSTITUTE,
			RELATIONSHIP_GROUP_SPECIAL,
			RELATIONSHIP_GROUP_MISSION_1,
			RELATIONSHIP_GROUP_MISSION_2,
			RELATIONSHIP_GROUP_MISSION_3,
			RELATIONSHIP_GROUP_MISSION_4,
			RELATIONSHIP_GROUP_MISSION_5,
			RELATIONSHIP_GROUP_MISSION_6,
			RELATIONSHIP_GROUP_MISSION_7,
			RELATIONSHIP_GROUP_MISSION_8,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_01,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_02,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_03,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_04,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_05,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_06,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_07,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_08,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_09,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_10,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_11,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_12,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_13,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_14,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_15,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_16,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_17,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_18,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_19,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_20,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_21,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_22,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_23,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_24,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_25,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_26,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_27,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_28,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_29,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_30,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_31,
			RELATIONSHIP_GROUP_NETWORK_PLAYER_32,
			RELATIONSHIP_GROUP_NETWORK_TEAM_1,
			RELATIONSHIP_GROUP_NETWORK_TEAM_2,
			RELATIONSHIP_GROUP_NETWORK_TEAM_3,
			RELATIONSHIP_GROUP_NETWORK_TEAM_4,
			RELATIONSHIP_GROUP_NETWORK_TEAM_5,
			RELATIONSHIP_GROUP_NETWORK_TEAM_6,
			RELATIONSHIP_GROUP_NETWORK_TEAM_7,
			RELATIONSHIP_GROUP_NETWORK_TEAM_8
		};

		public enum class eShootMode // check
		{
			SHOOT_MODE_AIM_ONLY,
			SHOOT_MODE_SINGLE_SHOT,
			SHOOT_MODE_SINGLE_SHOT_KEEP_AIM,
			SHOOT_MODE_BURST,
			SHOOT_MODE_CONTINUOUS
		};

		public enum class eVehiclePart
		{
			PART_CHASSIS,
			PART_SEAT_DSIDE_F,
			PART_SEAT_DSIDE_R,
			PART_SEAT_PSIDE_F,
			PART_SEAT_PSIDE_R,
			PART_DOOR_DSIDE_F,
			PART_DOOR_DSIDE_R,
			PART_DOOR_PSIDE_F,
			PART_DOOR_PSIDE_R,
			PART_WHEEL_LF,
			PART_WHEEL_RF,
			PART_WHEEL_LM,
			PART_WHEEL_RM,
			PART_WHEEL_LR,
			PART_WHEEL_RR,
			PART_SUSPENSION_LF,
			PART_SUSPENSION_RF,
			PART_SUSPENSION_LM,
			PART_SUSPENSION_RM,
			PART_SUSPENSION_LR,
			PART_SUSPENSION_RR,
			PART_TRANSMISSION_F,
			PART_TRANSMISSION_M,
			PART_TRANSMISSION_R,
			PART_HUB_LF,
			PART_HUB_RF,
			PART_HUB_LR,
			PART_HUB_RR,
			PART_WINDSCREEN,
			PART_WINDSCREEN_R,
			PART_WINDOW_LF,
			PART_WINDOW_RF,
			PART_WINDOW_LR,
			PART_WINDOW_RR,
			PART_BODYSHELL,
			PART_BUMPER_F,
			PART_BUMPER_R,
			PART_WING_RF,
			PART_WING_LF,
			PART_BONNET,
			PART_BOOT,
			PART_EXHAUST,
			PART_EXHAUST_2,
			PART_EXHAUST_3,
			PART_EXHAUST_4,
			PART_ENGINE,
			PART_OVERHEAT,
			PART_OVERHEAT_2,
			PART_PETROLCAP,
			PART_PETROLTANK,
			PART_HEADLIGHT_L,
			PART_HEADLIGHT_R,
			PART_TAILLIGHT_L,
			PART_TAILLIGHT_R,
			PART_INDICATOR_LF,
			PART_INDICATOR_RF,
			PART_INDICATOR_LR,
			PART_INDICATOR_RR,
			PART_BRAKELIGHT_L,
			PART_BRAKELIGHT_R,
			PART_BRAKELIGHT_M,
			PART_REVERSINGLIGHT_L,
			PART_REVERSINGLIGHT_R,
			PART_NUMBERPLATE,
			PART_INTERIORLIGHT,
			PART_SIREN1,
			PART_SIREN2,
			PART_SIREN3,
			PART_SIREN4,
			PART_SIREN5,
			PART_SIREN6,
			PART_SIREN7,
			PART_SIREN8,
			PART_SIREN_GLASS1,
			PART_SIREN_GLASS2,
			PART_SIREN_GLASS3,
			PART_SIREN_GLASS4,
			PART_SIREN_GLASS5,
			PART_SIREN_GLASS6,
			PART_SIREN_GLASS7,
			PART_SIREN_GLASS8,
			PART_MISC_A,
			PART_MISC_B,
			PART_MISC_C,
			PART_MISC_D,
			PART_MISC_E,
			PART_MISC_F,
			PART_MISC_G,
			PART_MISC_H,
			PART_EXTRA_1,
			PART_EXTRA_2,
			PART_EXTRA_3,
			PART_EXTRA_4,
			PART_EXTRA_5,
			PART_EXTRA_6,
			PART_EXTRA_7,
			PART_EXTRA_8,
			PART_EXTRA_9,
			PART_EXTRA_10,

			PART_BOAT_STATIC_PROP = PART_EXTRA_1,
			PART_BOAT_MOVING_PROP,
			PART_BOAT_STATIC_PROP2,
			PART_BOAT_MOVING_PROP2,
			PART_BOAT_RUDDER,
			PART_BOAT_RUDDER2,

			PART_BIKE_CHASSIS = PART_EXTRA_1,
			PART_BIKE_SEAT_F,
			PART_BIKE_SEAT_R,
			PART_BIKE_FORKS_U,
			PART_BIKE_FORKS_L,
			PART_BIKE_HANDLEBARS,
			PART_BIKE_HBGRIP_L,
			PART_BIKE_HBGRIP_R,
			PART_BIKE_WHEEL_F,
			PART_BIKE_SWINGARM,
			PART_BIKE_WHEEL_R,
			PART_BIKE_RIDER,

			PART_TRAIN_WHEEL_RF1_DUMMY = PART_EXTRA_1,
			PART_TRAIN_WHEEL_RF2_DUMMY,
			PART_TRAIN_WHEEL_RF3_DUMMY,
			PART_TRAIN_WHEEL_RB1_DUMMY,
			PART_TRAIN_WHEEL_RB2_DUMMY,
			PART_TRAIN_WHEEL_RB3_DUMMY,
			PART_TRAIN_WHEEL_LF1_DUMMY,
			PART_TRAIN_WHEEL_LF2_DUMMY,
			PART_TRAIN_WHEEL_LF3_DUMMY,
			PART_TRAIN_WHEEL_LB1_DUMMY,
			PART_TRAIN_WHEEL_LB2_DUMMY,
			PART_TRAIN_WHEEL_LB3_DUMMY,
			PART_TRAIN_BOGIE_FRONT,
			PART_TRAIN_BOGIE_REAR,

			PART_HELI_STATIC_ROTOR1 = PART_EXTRA_1,
			PART_HELI_MOVING_ROTOR1,
			PART_HELI_STATIC_ROTOR2,
			PART_HELI_MOVING_ROTOR2,
			PART_HELI_RUDDER,
			PART_HELI_ELEVATORS,

			PART_PLANE_STATIC_PROP = PART_EXTRA_1,
			PART_PLANE_MOVING_PROP,
			PART_PLANE_STATIC_PROP2,
			PART_PLANE_MOVING_PROP2,
			PART_PLANE_RUDDER,
			PART_PLANE_ELEVATOR_L,
			PART_PLANE_ELEVATOR_R,
			PART_PLANE_AILERON_L,
			PART_PLANE_AILERON_R,
		};

		public enum class eVehicleWheel
		{
			VEHICLE_WHEEL_LF,
			VEHICLE_WHEEL_RF,
			VEHICLE_WHEEL_LM,
			VEHICLE_WHEEL_RM,
			VEHICLE_WHEEL_LR,
			VEHICLE_WHEEL_RR
		};

		public enum class eVehicleWindow
		{
			VEHICLE_WINDOW_LF,
			VEHICLE_WINDOW_RF,
			VEHICLE_WINDOW_LR,
			VEHICLE_WINDOW_RR,
			VEHICLE_WINDSCREEN,
			VEHICLE_WINDSCREEN_R
		};

		public enum class eVehicleType
		{
			VEHICLE_TYPE_AUTOMOBILE,
			VEHICLE_TYPE_BIKE,
			VEHICLE_TYPE_BOAT,
			VEHICLE_TYPE_TRAIN,
			VEHICLE_TYPE_HELI,
			VEHICLE_TYPE_PLANE,
		};

		public enum class eVehicleCameraType
		{
			VEHICLE_CAMERA_AUTOMOBILE,
			VEHICLE_CAMERA_BIKE,
			VEHICLE_CAMERA_HELI,
			VEHICLE_CAMERA_PLANE,
			VEHICLE_CAMERA_BOAT,

			VEHICLE_CAMERA_BIKE_E1 = 7,
			VEHICLE_CAMERA_HELI_E2,
		};

		public enum class eVehicleCreatedBy
		{
			RANDOM_VEHICLE = 1,
			MISSION_VEHICLE = 2,
			PARKED_VEHICLE = 3,
			PERMANENT_VEHICLE = 4,
		};

		/// <summary>
		/// Euphoria related (natives *NM_MESSAGE)
		/// </summary>
		public enum class eNmID
		{
			NM000_STOP_ALL_BEHAVIOURS,
			NM001,
			NM002_START,
			NM003_ACTIVE_POSE,
			NM004,
			NM005_MASK,
			NM006_INCOMING_TRANSFORMS,
			NM007,
			NM008_BODY_RELAX,
			NM009,
			NM010_RELAXATION,
			NM011_MASK,
			NM012_HOLD_POSE,
			NM013_DAMPING,
			NM014_CONFIGURE_BALANCE,
			NM015,
			NM016_STEP_HEIGHT,
			NM017_LEG_STIFFNESS,
			NM018_TAPER_KNEE_STRENGTH,
			NM019_BALANCE_ABORT_THRESHOLD,
			NM020_STEP_CLAMP_SCALE,
			NM021_CONFIGURE_BALANCE_RESET,
			NM022,
			NM023_DEFINE_ATTACHED_OBJECT,
			NM024,
			NM025_PART_INDEX,
			NM026_WORLD_POS,
			NM027_OBJECT_MASS,
			NM028_SET_STIFFNESS,
			NM029,
			NM030_MASK,
			NM031_BODY_STIFFNESS,
			NM032_DAMPING,
			NM033_BODY_ROLL_UP,
			NM034_ROLL_UP,
			NM035_MASK,
			NM036_STIFFNESS,
			NM037_LEG_PUSH,
			NM038_ARM_REACH_AMOUNT,
			NM039_USE_ARM_TO_SLOW_DOWN,
			NM040_ASYMMETRICAL_LEGS,
			NM041_BODY_WRITHE,
			NM042,
			NM043_ARM_STIFFNESS,
			NM044_LEG_STIFFNESS,
			NM045_BACK_STIFFNESS,
			NM046_LEG_PERIOD,
			NM047_ARM_PERIOD,
			NM048_BACK_PERIOD,
			NM049_LEG_DAMPING,
			NM050_ARM_DAMPING,
			NM051_BACK_DAMPING,
			NM052_LEG_AMPLITUDE,
			NM053_ARM_AMPLITUDE,
			NM054_BACK_AMPLITUDE,
			NM055_KNEE_AMPLITUDE,
			NM056_ELBOW_AMPLITUDE,
			NM057_MASK,
			NM058_ROLL_OVER_FLAG,
			NM059_ARMS_WINDMILL_ADAPTIVE,
			NM060,
			NM061_ARM_STIFFNESS,
			NM062_BODY_STIFFNESS,
			NM063_PERIOD,
			NM064_AMPLITUDE,
			NM065_PHASE,
			NM066_DISABLE_ON_IMPACT,
			NM067_PEDAL_LEGS,
			NM068,
			NM069_BACK_PEDAL,
			NM070_LEG_STIFFNESS,
			NM071_PEDAL_LEFT_LEG,
			NM072_PEDAL_RIGHT_LEG,
			NM073_RADIUS,
			NM074_ANGULAR_SPEED,
			NM075_PEDAL_OFFSET,
			NM076_SPEED_ASYMMETRY,
			NM077_ADAPTIVE_PEDAL4_DRAGGING,
			NM078_ANG_SPEED_MULTIPLIER4_DRAGGING,
			NM079_BODY_BALANCE,
			NM080_BALANCE,
			NM081_BODY_STIFFNESS,
			NM082_DAMPING,
			NM083_ELBOW,
			NM084_SHOULDER,
			NM085_MAX_STEPS,
			NM086_USE_HEAD_LOOK,
			NM087_HEAD_LOOK_POS,
			NM088_HEAD_LOOK_INSTANCE_INDEX,
			NM089_HEAD_LOOK_ALWAYS_TIMEOUT,
			NM090_SOMERSAULT_ANGLE,
			NM091_SOMERSAULT_ANGLE_THRESHOLD,
			NM092_SIDE_SOMERSAULT_ANGLE,
			NM093_SIDE_SOMERSAULT_ANGLE_THRESHOLD,
			NM094_RETURNING_TO_BALANCE_ARMS_OUT,
			NM095_ARMS_OUT_ON_PUSH,
			NM096_ARMS_OUT_STRAIGHTEN_ELBOWS,
			NM097_ARMS_OUT_MIN_LEAN2,
			NM098_BODY_TURN_TIMEOUT,
			NM099_ANG_VEL_MULTIPLIER,
			NM100_ANG_VEL_THRESHOLD,
			NM101_ARMS_OUT_ON_PUSH_MULTIPLIER,
			NM102_ARMS_OUT_ON_PUSH_TIMEOUT,
			NM103_USE_BODY_TURN,
			NM104_ELBOW_ANGLE_ON_CONTACT,
			NM105_BEND_ELBOWS_TIME,
			NM106_BEND_ELBOWS_GAIT,
			NM107_HEAD_LOOK_AT_VEL_PROB,
			NM108_TURN_OFF_PROB,
			NM109_TURN2_VEL_PROB,
			NM110_TURN_AWAY_PROB,
			NM111_TURN_LEFT_PROB,
			NM112_TURN_RIGHT_PROB,
			NM113_TURN2_TARGET_PROB,
			NM114_LEAN_IN_DIRECTION,
			NM115,
			NM116_DIR,
			NM117_LEAN_AMOUNT,
			NM118_APPLY_AS_FORCE,
			NM119_LEAN_TO_POSITION,
			NM120,
			NM121_POS,
			NM122_LEAN_AMOUNT,
			NM123_APPLY_AS_FORCE,
			NM124_LEAN_TOWARDS_OBJECT,
			NM125,
			NM126_OFFSET,
			NM127_LEAN_AMOUNT,
			NM128_INSTANCE_INDEX,
			NM129_APPLY_AS_FORCE,
			NM130_BRACE_FOR_IMPACT,
			NM131,
			NM132_POS,
			NM133_LOOK,
			NM134_INSTANCE_INDEX,
			NM135_BRACE_DISTANCE,
			NM136_REACH_ABSORBTION_TIME,
			NM137_TARGET_PREDICTION_TIME,
			NM138_BODY_STIFFNESS,
			NM139_GRAB_DONT_LET_GO,
			NM140_GRAB_STRENGTH,
			NM141_GRAB_DISTANCE,
			NM142_GRAB_REACH_ANGLE,
			NM143_GRAB_HOLD_TIMER,
			NM144_LEG_STIFFNESS,
			NM145_UPPER_BODY_FLINCH,
			NM146,
			NM147_POS,
			NM148_LEFT_HANDED,
			NM149_RIGHT_HANDED,
			NM150_HAND_DISTANCE_VERTICAL,
			NM151_HAND_DISTANCE_LEFT_RIGHT,
			NM152_HAND_DISTANCE_FRONT_BACK,
			NM153_BODY_STIFFNESS,
			NM154_BODY_DAMPING,
			NM155_BACK_BEND_AMOUNT,
			NM156_USE_LEFT_ARM,
			NM157_USE_RIGHT_ARM,
			NM158_NOISE_SCALE,
			NM159_NEW_HIT,
			NM160_TURN_TOWARDS,
			NM161_GRAB,
			NM162_RIGHT_ARM_GRAB,
			NM163_BODY_STIFFNESS,
			NM164_GRAB_STRENGTH,
			NM165_POS1,
			NM166_POS2,
			NM167_POS3,
			NM168_POS4,
			NM169_NORMAL_L,
			NM170_NORMAL_R,
			NM171_LINEGRAB,
			NM172_SURFACE_GRAB,
			NM173_JUSTBRACE,
			NM174_TRY_TO_PULL_UP,
			NM175_USE_LEFT,
			NM176_USE_RIGHT,
			NM177_INSTANCE_INDEX,
			NM178_DONT_LET_GO,
			NM179_GRAB_DIST,
			NM180_REACH_ANGLE,
			NM181_ONE_SIDE_REACH_ANGLE,
			NM182_PULL_UP_STRENGTH_LEFT,
			NM183_PULL_UP_STRENGTH_RIGHT,
			NM184_PULL_UP_TIME,
			NM185_GRAB_HOLD_MAX_TIMER,
			NM186_INSTANCE_PART_INDEX,
			NM187,
			NM188_LEFT_ARM_GRAB,
			NM189_CATCH_FALL,
			NM190_CATCH_FALL_2,
			NM191_LEGS_STIFFNESS,
			NM192_ARMS_STIFFNESS,
			NM193_TORSO_STIFFNESS,
			NM194_BACKWARDS_MIN_ARM_OFFSET,
			NM195_FORWARD_MAX_ARM_OFFSET,
			NM196_Z_AXIS_SPIN_REDUCTION,
			NM197_USE_HEAD_LOOK,
			NM198_SHOT,
			NM199_SHOT,
			NM200_BODY_STIFFNESS,
			NM201_BODY_PART,
			NM202_CROUCHING,
			NM203_REACH_FOR_WOUND,
			NM204_FLING,
			NM205_CHICKEN_ARMS,
			NM206_GRAB_HOLD_TIME,
			NM207_MAX_STEPS,
			NM208_LOOSENESS_AMOUNT,
			NM209_STABLE_HANDS_AND_NECK,
			NM210_USE_HEAD_LOOK,
			NM211_HIT_POINT,
			NM212_BULLET_VEL,
			NM213_NORMAL,
			NM214_HEAD_LOOK,
			NM215_TIME_BEFORE_REACH_FOR_WOUND,
			NM216_TIME_BEFORE_COLLAPSE_WOUND_LEG,
			NM217_SPINE_PAIN_TIME,
			NM218_SPINE_PAIN_MULTIPLIER,
			NM219_SPINE_PAIN_TWIST_MULTIPLIER,
			NM220_USE_CATCH_FALL_ON_FALL,
			NM221_HEAD_LOOK_AT_WOUND_MIN_TIMER,
			NM222_HEAD_LOOK_AT_WOUND_MAX_TIMER,
			NM223_HEAD_LOOK_AT_HEAD_POS_MIN_TIMER,
			NM224_HEAD_LOOK_AT_HEAD_POS_MAX_TIMER,
			NM225_MELEE,
			NM226_ADD_SHOCK_SPIN,
			NM227_RANDOMIZE_SHOCK_SPIN_DIRECTION,
			NM228_ALWAYS_ADD_SHOCK_SPIN,
			NM229_SHOCK_SPIN_MIN,
			NM230_SHOCK_SPIN_MAX,
			NM231_SHOCK_SPIN_LIFT_FORCE_MULT,
			NM232_SHOCK_SPIN_DECAY_MULT,
			NM233_SHOCK_SPIN_SCALE_PER_COMPONENT,
			NM234_SHOT_RELAX,
			NM235,
			NM236_RELAX_PERIOD,
			NM237_HEAD_LOOK,
			NM238,
			NM239_DAMPING,
			NM240_STIFFNESS,
			NM241_INSTANCE_INDEX,
			NM242_VEL,
			NM243_POS,
			NM244_ALWAYS_LOOK,
			NM245_ALWAYS_EYES_HORIZONTAL,
			NM246_HIGH_FALL,
			NM247_HIGH_FALL,
			NM248_BODY_STIFFNESS,
			NM249_BODYDAMPING,
			NM250_PD_STRENGTH,
			NM251_CRASH_OR_LAND_CUT_OFF,
			NM252_LAND_CUT_OFF_VELOCITY,
			NM253_CATCHFALLTIME,
			NM254_ARMS_UP,
			NM255_LEG_RADIUS,
			NM256_LEG_ANG_SPEED,
			NM257_ARM_PERIOD,
			NM258_ARM_AMPLITUDE,
			NM259_FOWARD_ROLL,
			NM260_AIM_ANGLE_BASE,
			NM261_SIDE_D,
			NM262_FOWARD_OFFSET_OF_LEG_IK,
			NM263_FOWARD_VEL_ROTATION,
			NM264_ORIENTATE_BODY_TO_FALL_DIRECTION,
			NM265_USE_ZERO_POSE,
			NM266_IGNOR_WORLD_COLLISIONS,
			NM267_STAY_UPRIGHT,
			NM268,
			NM269_STIFFNESS,
			NM270_ROLL_DOWN_STAIRS,
			NM271,
			NM272_STIFFNESS,
			NM273_DAMPING,
			NM274_FORCEMAG,
			NM275_ASYMMETRY,
			NM276_M_USE_ARM_TO_SLOW_DOWN,
			NM277_USE_ZERO_POSE,
			NM278_SPIN_WHEN_IN_AIR,
			NM279_M_LEG_PUSH,
			NM280_ARM_REACH_LENGTH,
			NM281_M_ARM_REACH_AMOUNT,
			NM282_TRY_TO_AVOID_HEADBUTTING_GROUND,
			NM283_USE_CUSTOM_ROLL_DIR,
			NM284_CUSTOM_ROLL_DIR,
			NM285_STIFFNESS_DECAY_TIME,
			NM286_STIFFNESS_DECAY_TARGET,
			NM287_ASYMMETRICAL_LEGS,
			NM288_Z_AXIS_SPIN_REDUCTION,
			NM289_FALL_OVER_WALL,
			NM290,
			NM291_BODY_STIFFNESS,
			NM292_DAMPING,
			NM293_MAG_OF_FORCE,
			NM294_MAX_DISTANCE_FROM_PEL_TO_HIT_POINT,
			NM295_USE_SPECIFIED_POINT,
			NM296_FALL_OVER_POINT,
			NM297_FALL_OVER_EDGE,
			NM298_BODY_TWIST,
			NM299_POINT_ARM,
			NM300,
			NM301_TARGET,
			NM302_TWIST,
			NM303_ARM_STRAIGHTNESS,
			NM304_USE_LEFT_ARM,
			NM305_ARM_STIFFNESS,
			NM306_ARM_DAMPING,
			NM307_INSTANCE_INDEX,
			NM308_POINT_SWING_LIMIT,
			NM309_USE_ZERO_POSE_WHEN_NOT_POINTING
		};

		public enum class eModelInfoType
		{
			MODEL_INFO_INSTANCE = 1,
			MODEL_INFO_MLO = 2,
			MODEL_INFO_TIME = 3,
			MODEL_INFO_WEAPON = 4,
			MODEL_INFO_VEHICLE = 5,
			MODEL_INFO_PED = 6,
		};

		public enum class eExplosion
		{
			EXPLOSION_GRENADE,
			EXPLOSION_MOLOTOV,
			EXPLOSION_ROCKET,
			EXPLOSION_HI_OCTANE,
			EXPLOSION_CAR,
			EXPLOSION_PLANE,
			EXPLOSION_PETROL_PUMP,
			EXPLOSION_BIKE,
			EXPLOSION_DIR_STEAM,
			EXPLOSION_DIR_FLAME,
			EXPLOSION_DIR_WATER_HYDRANT,
			EXPLOSION_DIR_GAS_CANISTER,
			EXPLOSION_BOAT,
			EXPLOSION_SHIP_DESTROY,
			EXPLOSION_TRUCK,
			EXPLOSION_EPISODIC_1, //Grenade launcher
			EXPLOSION_EPISODIC_2, //explosive shotgun
			EXPLOSION_EPISODIC_3, //Anhialator bullets
			EXPLOSION_EPISODIC_4, //APC explosive rounds
			EXPLOSION_EPISODIC_5, //Buzzard heli rockets
			EXPLOSION_EPISODIC_6, //Non-sorted explosions for Sexy Time mission/red explosion
			EXPLOSION_EPISODIC_7, //Sitcky bomb explosions
			EXPLOSION_EPISODIC_8, //Super punch cheat explosions
			EXPLOSION_EPISODIC_9, //invisible and will lag out explosions
			EXPLOSION_EPISODIC_10,// Invisible and will lag out explosions
			EXPLOSION_UNKNOWN, // Freezes/invisible and will lag out explosions
		};

		public enum class ePadControls
		{
			INPUT_NEXT_CAMERA,
			INPUT_SPRINT,
			INPUT_JUMP,
			INPUT_ENTER,
			INPUT_ATTACK,
			INPUT_ATTACK2,
			INPUT_AIM,
			INPUT_LOOK_BEHIND,
			INPUT_NEXT_WEAPON,
			INPUT_PREV_WEAPON,
			INPUT_NEXT_TARGET_LEFT,
			INPUT_NEXT_TARGET_RIGHT,
			INPUT_MOVE_LEFT,
			INPUT_MOVE_RIGHT,
			INPUT_MOVE_UP,
			INPUT_MOVE_DOWN,
			INPUT_LOOK_LEFT,
			INPUT_LOOK_RIGHT,
			INPUT_LOOK_UP,
			INPUT_LOOK_DOWN,
			INPUT_DUCK,
			INPUT_PHONE_TAKE_OUT,
			INPUT_PHONE_PUT_AWAY,
			INPUT_PICKUP,
			INPUT_SNIPER_ZOOM_IN,
			INPUT_SNIPER_ZOOM_OUT,
			INPUT_SNIPER_ZOOM_IN_ALTERNATE,
			INPUT_SNIPER_ZOOM_OUT_ALTERNATE,
			INPUT_COVER,
			INPUT_RELOAD,
			INPUT_VEH_MOVE_LEFT,
			INPUT_VEH_MOVE_RIGHT,
			INPUT_VEH_MOVE_UP,
			INPUT_VEH_MOVE_DOWN,
			INPUT_VEH_GUN_LEFT,
			INPUT_VEH_GUN_RIGHT,
			INPUT_VEH_GUN_UP,
			INPUT_VEH_GUN_DOWN,
			INPUT_VEH_ATTACK,
			INPUT_VEH_ATTACK2,
			INPUT_VEH_ACCELERATE,
			INPUT_VEH_BRAKE,
			INPUT_VEH_HEADLIGHT,
			INPUT_VEH_EXIT,
			INPUT_VEH_HANDBRAKE,
			INPUT_VEH_HANDBRAKE_ALT,
			INPUT_VEH_HOTWIRE_LEFT,
			INPUT_VEH_HOTWIRE_RIGHT,
			INPUT_VEH_LOOK_LEFT, // single control will break camera, pressing both will look behind
			INPUT_VEH_LOOK_RIGHT, // single control will break camera, pressing both will look behind
			INPUT_VEH_LOOK_BEHIND,
			INPUT_VEH_CIN_CAM,
			INPUT_VEH_NEXT_RADIO,
			INPUT_VEH_PREV_RADIO,
			INPUT_VEH_HORN,
			INPUT_VEH_FLY_THROTTLE_UP,
			INPUT_VEH_FLY_THROTTLE_DOWN,
			INPUT_VEH_FLY_YAW_LEFT,
			INPUT_VEH_FLY_YAW_RIGHT,
			INPUT_MELEE_ATTACK1,
			INPUT_MELEE_ATTACK2,
			INPUT_MELEE_ATTACK3,
			INPUT_MELEE_KICK,
			INPUT_MELEE_BLOCK,
			INPUT_FRONTEND_DOWN,
			INPUT_FRONTEND_UP,
			INPUT_FRONTEND_LEFT,
			INPUT_FRONTEND_RIGHT,
			INPUT_FRONTEND_RDOWN,
			INPUT_FRONTEND_RUP,
			INPUT_FRONTEND_RLEFT,
			INPUT_FRONTEND_RRIGHT,
			INPUT_FRONTEND_AXIS_X,
			INPUT_FRONTEND_AXIS_Y,
			INPUT_FRONTEND_RIGHT_AXIS_X,
			INPUT_FRONTEND_RIGHT_AXIS_Y,
			INPUT_FRONTEND_PAUSE,
			INPUT_FRONTEND_ACCEPT,
			INPUT_FRONTEND_CANCEL,
			INPUT_FRONTEND_X,
			INPUT_FRONTEND_Y,
			INPUT_FRONTEND_LB,
			INPUT_FRONTEND_RB,
			INPUT_FRONTEND_LT,
			INPUT_FRONTEND_RT,
			INPUT_MELEE_ATTACK4,
			INPUT_ZOOM_RADAR,
			INPUT_FREE_AIM,
			INPUT_MOUSE_UD,
			INPUT_MOUSE_LR,
			INPUT_MOVE_KEY_FB,
			INPUT_MOVE_KEY_LR,
			INPUT_MOVE_KEY_STUNTJUMP,
			INPUT_MOUSE_WHEEL_UP,
			INPUT_MOUSE_WHEEL_DOWN,
			INPUT_FRONTEND_AXIS_UD,
			INPUT_FRONTEND_AXIS_LR,
			INPUT_FRONTEND_LEGEND,
			INPUT_FRONTEND_APPLY,
			INPUT_FRONTEND_SHOWSCORE,
			INPUT_WEAPON_UNARMED,
			INPUT_WEAPON_MELEE,
			INPUT_WEAPON_HANDGUN,
			INPUT_WEAPON_SHOTGUN,
			INPUT_WEAPON_SMG,
			INPUT_WEAPON_RIFLE,
			INPUT_WEAPON_SNIPER,
			INPUT_WEAPON_HEAVY,
			INPUT_WEAPON_THROWN,
			INPUT_WEAPON_SPECIAL,
			INPUT_VEH_KEY_UD,
			INPUT_VEH_KEY_LR,
			INPUT_VEH_NEXT_WEAPON,
			INPUT_VEH_PREV_WEAPON,
			INPUT_TURN_OFF_RADIO,
			INPUT_FRONTEND_MINIGAME_1,
			INPUT_FRONTEND_MINIGAME_2,
			INPUT_FRONTEND_MINIGAME_3,
			INPUT_FRONTEND_MINIGAME_4,
			INPUT_FRONTEND_MODEL_SCREEN,
			INPUT_FRONTEND_VEHICLE_TOGGLE,
			INPUT_FRONTEND_DELETE_FILTER,
			INPUT_FRONTEND_REFRESH,
			INPUT_FRONTEND_PLAYER_LIST,
			INPUT_TEXT_CHAT_TOGGLE,
			INPUT_TEXT_CHAT_TEAM,
			INPUT_TEXT_CHAT_UNIVERSAL,
			INPUT_TEXT_CHAT_RESULTS_TOGGLE,
			INPUT_TEXT_CHAT_Y,
			INPUT_FRONTEND_LOCK_LOBBY,
			INPUT_KB_UP,
			INPUT_KB_DOWN,
			INPUT_KB_LEFT,
			INPUT_KB_RIGHT,
			INPUT_NEXT_TRACK,
			INPUT_PREV_TRACK,
			INPUT_DROP_WEAPON,
			INPUT_MOUSE_LMB,
			INPUT_MOUSE_RMB,
			INPUT_FE_MOUSE_UD, // helicopter mouse controls
			INPUT_FE_MOUSE_LR, // helicopter mouse controls
			INPUT_VEH_FLY_PITCH_UP,
			INPUT_VEH_FLY_PITCH_DOWN,
			INPUT_VEH_FLY_ROLL_LEFT,
			INPUT_VEH_FLY_ROLL_RIGHT,
			INPUT_REPLAY_PLAY,
			INPUT_REPLAY_SAVE_TO_HDD,
			INPUT_REPLAY_LOAD_FROM_HDD,
			INPUT_REPLAY_EXIT,
			INPUT_FRONTEND_MARKER_DELETE,
			INPUT_FRONTEND_REPLAY_PAUSE,
			INPUT_FRONTEND_REPLAY_REWIND,
			INPUT_FRONTEND_REPLAY_FFWD,
			INPUT_FRONTEND_REPLAY_NEWMARKER,
			INPUT_FRONTEND_REPLAY_RECORD,
			INPUT_FRONTEND_REPLAY_SCREENSHOT,
			INPUT_FRONTEND_REPLAY_HIDEHUD,
			INPUT_FRONTEND_REPLAY_STARTPOINT,
			INPUT_FRONTEND_REPLAY_ENDPOINT,
			INPUT_FRONTEND_REPLAY_ADVANCE,
			INPUT_FRONTEND_REPLAY_BACK,
			INPUT_FRONTEND_REPLAY_SHOWHOTKEY,
			INPUT_FRONTEND_REPLAY_TOOLS,
			INPUT_FRONTEND_REPLAY_RESTART,
			INPUT_FRONTEND_REPLAY_CYCLEMARKERLEFT,
			INPUT_FRONTEND_REPLAY_CYCLEMARKERRIGHT,
			INPUT_FRONTEND_AXIS_FWD,
			INPUT_FRONTEND_AXIS_BACK,
			INPUT_FRONTEND_AXIS_LEFT,
			INPUT_FRONTEND_AXIS_RIGHT,
			INPUT_FRONTEND_DEFINITION,
			INPUT_FRONTEND_F6,
			INPUT_FE_REPLAY_TOGGLETIME,
			INPUT_FE_REPLAY_TOGGLETIPS,
			INPUT_FE_REPLAY_PREVIEW,
			INPUT_FRONTEND_PASTE,
			INPUT_FRONTEND_CUT,
			INPUT_FRONTEND_COPY,
			INPUT_VOICE_CHAT,
			INPUT_SNIPER_ZOOM_IN_KB,
			INPUT_SNIPER_ZOOM_OUT_KB,
			INPUT_KB_PHONE_ACCEPT,
			INPUT_KB_PHONE_CANCEL,
			INPUT_VEH_ATTACK3_KB,
			INPUT_DETONATE,
			INPUT_VEH_MOVE_LEFT_2,
			INPUT_VEH_MOVE_RIGHT_2,
		};

		public enum class eAudPlayerRadioStates
		{
			PLAYER_RADIO_OFF,
			PLAYER_RADIO_STARTING,
			PLAYER_RADIO_PLAYING,
			PLAYER_RADIO_FROZEN,
			PLAYER_RADIO_STOPPING,
			PLAYER_RADIO_RETUNING
		};

		public enum class ePool
		{
			PedPool,
			VehiclePool,
			ObjectPool,
			BuildingPool,
			CameraPool,
			TaskPool,
			InteriorInstPool,
			VehicleStructPool,
			PedMoveBlendPool,
			DummyPedPool,
			DummyTaskPool,
			UnkPedDataPool,
			PedIntelligencePool,
			AnimBlenderPool,
			FragInstNMGtaPool,
			PedDataPool,
			QuadTreeNodePool,
			TxdPool,
			IplPool,
			PedTargettingPool,
			StuntJumpPool,

			ScriptStorePool
		};

		public enum class eStoreType
		{
			Invalid,
			VehicleModelStore,
			PedModelStore
		};

		/// <summary>
		/// All available tasks.
		/// </summary>
		public enum class eTask
		{
			TASK_SIMPLE_MOVE_PLAYER = 2,
			TASK_COMPLEX_PLAYER_ON_FOOT = 4,
			TASK_COMPLEX_PLAYER_GUN = 6,
			TASK_COMPLEX_PLAYER_PLACE_CAR_BOMB = 7,
			TASK_COMPLEX_PLAYER_IDLES = 8,
			TASK_COMPLEX_MEDIC_TREAT_INJURED_PED = 100,
			TASK_COMPLEX_DRIVE_FIRE_TRUCK = 107,
			TASK_COMPLEX_MEDIC_DRIVER = 112,
			TASK_COMPLEX_MEDIC_PASSENGER = 113,
			TASK_COMPLEX_PLAYER_SETTINGS_TASK = 115,
			TASK_SIMPLE_STAND_STILL = 203,
			TASK_SIMPLE_GET_UP = 205,
			TASK_COMPLEX_GET_UP_AND_STAND_STILL = 206,
			TASK_SIMPLE_FALL = 207,
			TASK_COMPLEX_FALL_AND_GET_UP = 208,
			TASK_SIMPLE_JUMP_LAUNCH = 210,
			TASK_COMPLEX_JUMP = 211,
			TASK_COMPLEX_DIE = 217,
			TASK_SIMPLE_DEAD = 218,
			TASK_SIMPLE_TIRED = 219,
			TASK_COMPLEX_SIT_IDLE = 221,
			TASK_COMPLEX_SIT_DOWN_THEN_IDLE_THEN_STAND_UP = 223,
			TASK_COMPLEX_HIT_RESPONSE = 230,
			TASK_SIMPLE_JUMP_IN_AIR = 241,
			TASK_SIMPLE_JUMP_LAND = 242,
			TASK_COMPLEX_SEQUENCE = 244,
			TASK_COMPLEX_ON_FIRE = 250,
			TASK_SIMPLE_CLIMB = 254,
			TASK_COMPLEX_IN_WATER = 268,
			TASK_SIMPLE_TRIGGER_LOOK_AT = 269,
			TASK_COMPLEX_INJURED_ON_GROUND = 278,
			TASK_SIMPLE_DO_NOTHING = 281,
			TASK_SIMPLE_MOVE_DO_NOTHING = 283,
			TASK_COMPLEX_CONTROL_MOVEMENT = 285,
			TASK_COMPLEX_MOVE_SEQUENCE = 286,
			TASK_COMPLEX_CLIMB_LADDER = 287,
			TASK_COMPLEX_CLIMB_LADDER_FULLY = 289,
			TASK_COMPLEX_MOVE_AROUND_COVER_POINTS = 290,
			TASK_SIMPLE_PLAY_RANDOM_AMBIENTS = 291,
			TASK_SIMPLE_MOVE_IN_AIR = 293,
			TASK_COMPLEX_PICK_UP_OBJECT = 314,
			TASK_COMPLEX_PICK_UP_AND_CARRY_OBJECT = 315,
			TASK_SIMPLE_OPEN_DOOR = 317,
			TASK_SIMPLE_SWAP_WEAPON = 319,
			TASK_COMPLEX_SHOCKING_EVENT_WATCH = 321,
			TASK_COMPLEX_SHOCKING_EVENT_FLEE = 322,
			TASK_COMPLEX_SHOCKING_EVENT_GOTO = 323,
			TASK_COMPLEX_SHOCKING_EVENT_HURRY_AWAY = 324,
			TASK_SIMPLE_PUT_ON_HELMET = 325,
			TASK_SIMPLE_TAKE_OFF_HELMET = 326,
			TASK_COMPLEX_CAR_REACT_TO_VEHICLE_COLLISION = 327,
			TASK_COMPLEX_REACT_TO_PED_RAN_OVER = 328,
			TASK_COMPLEX_CAR_REACT_TO_VEHICLE_COLLISION_GET_OUT = 329,
			TASK_COMPLEX_STATIONARY_SCENARIO = 350,
			TASK_COMPLEX_SEATED_SCENARIO = 351,
			TASK_COMPLEX_DRIVING_SCENARIO = 353,
			TASK_COMPLEX_MOVE_BETWEEN_POINTS_SCENARIO = 354,
			TASK_COMPLEX_CHAT_SCENARIO = 355,
			TASK_COMPLEX_DRIVE_WANDER_FOR_TIME = 359,
			TASK_COMPLEX_GET_IN_CAR_SCENARIO = 361,
			TASK_COMPLEX_MOBILE_CHAT_SCENARIO = 363,
			TASK_COMPLEX_POLICE_SNIPER_SCENARIO = 365,
			TASK_COMPLEX_MOBILE_MAKE_CALL = 366,
			TASK_COMPLEX_MELEE = 431,
			TASK_SIMPLE_MOVE_MELEE_MOVEMENT = 432,
			TASK_SIMPLE_MELEE_ACTION_RESULT = 433,
			TASK_COMPLEX_EVASIVE_STEP = 502,
			TASK_COMPLEX_MOVE_STEP_AWAY_FROM_COLLISION_OBJECTS = 516,
			TASK_COMPLEX_WALK_ROUND_ENTITY = 517,
			TASK_COMPLEX_LEAVE_CAR_AND_WANDER = 572,
			TASK_COMPLEX_INVESTIGATE_DEAD_PED = 600,
			TASK_COMPLEX_REACT_TO_GUN_AIMED_AT = 601,
			TASK_COMPLEX_EXTINGUISH_FIRES = 604,
			TASK_COMPLEX_AVOID_PLAYER_TARGETTING = 605,
			TASK_COMPLEX_STEAL_CAR = 702,
			TASK_COMPLEX_LEAVE_CAR_AND_FLEE = 706,
			TASK_COMPLEX_SCREAM_IN_CAR_THEN_LEAVE = 708,
			TASK_COMPLEX_CAR_DRIVE_BASIC = 709,
			TASK_COMPLEX_DRIVE_TO_POINT = 710,
			TASK_COMPLEX_CAR_DRIVE_WANDER = 711,
			TASK_COMPLEX_LEAVE_ANY_CAR = 714,
			TASK_COMPLEX_GET_OFF_BOAT = 716,
			TASK_COMPLEX_ENTER_ANY_CAR_AS_DRIVER = 717,
			TASK_COMPLEX_CAR_DRIVE_TIMED = 719,
			TASK_COMPLEX_DRIVE_POINT_ROUTE = 721,
			TASK_COMPLEX_CAR_SET_TEMP_ACTION = 723,
			TASK_COMPLEX_CAR_DRIVE_MISSION = 724,
			TASK_COMPLEX_CAR_DRIVE = 725,
			TASK_COMPLEX_CAR_DRIVE_MISSION_FLEE_SCENE = 726,
			TASK_COMPLEX_CAR_DRIVE_MISSION_KILLED_PED = 729,
			TASK_COMPLEX_PLAYER_DRIVE = 732,
			TASK_COMPLEX_NEW_GET_IN_VEHICLE = 734,
			TASK_COMPLEX_OPEN_VEHICLE_DOOR = 735,
			TASK_COMPLEX_CLIMB_INTO_VEHICLE = 736,
			TASK_COMPLEX_CLEAR_VEHICLE_SEAT = 737,
			TASK_COMPLEX_NEW_EXIT_VEHICLE = 738,
			TASK_COMPLEX_SHUFFLE_BETWEEN_SEATS = 739,
			TASK_COMPLEX_GANG_DRIVEBY = 740,
			TASK_COMPLEX_CLOSE_VEHICLE_DOOR = 741,
			TASK_COMPLEX_BACK_OFF = 742,
			TASK_COMPLEX_BE_ARRESTED_AND_DRIVEN_AWAY = 743,
			TASK_COMPLEX_ARRESTED_AI_PED_AND_DRIVE_AWAY = 744,
			TASK_COMPLEX_GO_TO_CAR_DOOR_AND_STAND_STILL = 800,
			TASK_SIMPLE_CAR_ALIGN = 801,
			TASK_SIMPLE_CAR_OPEN_DOOR_FROM_OUTSIDE = 802,
			TASK_SIMPLE_CAR_OPEN_LOCKED_DOOR_FROM_OUTSIDE = 803,
			TASK_SIMPLE_CAR_CLOSE_DOOR_FROM_INSIDE = 805,
			TASK_SIMPLE_CAR_CLOSE_DOOR_FROM_OUTSIDE = 806,
			TASK_SIMPLE_CAR_GET_IN = 807,
			TASK_SIMPLE_CAR_SHUFFLE = 808,
			TASK_SIMPLE_CAR_SET_PED_IN_VEHICLE = 811,
			TASK_SIMPLE_CAR_GET_OUT = 813,
			TASK_SIMPLE_CAR_JUMP_OUT = 814,
			TASK_SIMPLE_CAR_SET_PED_OUT = 816,
			TASK_SIMPLE_CAR_SLOW_DRAG_OUT_PED = 820,
			TASK_SIMPLE_CAR_SLOW_BE_DRAGGED_OUT = 821,
			TASK_SIMPLE_SET_PED_AS_AUTO_DRIVER = 827,
			TASK_SIMPLE_WAIT_UNTIL_PED_IS_OUT_OF_CAR = 829,
			TASK_SIMPLE_CREATE_CAR_AND_GET_IN = 832,
			TASK_SIMPLE_START_CAR = 835,
			TASK_SIMPLE_SHUNT = 836,
			TASK_SIMPLE_SMASH_CAR_WINDOW = 838,
			TASK_SIMPLE_MOVE_GO_TO_POINT = 900,
			TASK_COMPLEX_GO_TO_POINT_SHOOTING = 901,
			TASK_COMPLEX_GO_TO_POINT_AND_STAND_STILL = 903,
			TASK_COMPLEX_MOVE_FOLLOW_POINT_ROUTE = 905,
			TASK_COMPLEX_MOVE_SEEK_ENTITY = 907,
			TASK_COMPLEX_SMART_FLEE_POINT = 910,
			TASK_COMPLEX_SMART_FLEE_ENTITY = 911,
			TASK_COMPLEX_FOLLOW_LEADER_IN_FORMATION = 913,
			TASK_COMPLEX_GO_TO_ATTRACTOR = 915,
			TASK_COMPLEX_MOVE_AVOID_OTHER_PED_WHILE_WONDERING = 917,
			TASK_COMPLEX_GO_TO_POINT_ANY_MEANS = 918,
			TASK_COMPLEX_SEEK_ENTITY_ANY_MEANS = 922,
			TASK_COMPLEX_FOLLOW_LEADER_ANY_MEANS = 923,
			TASK_COMPLEX_GO_TO_POINT_AIMING = 924,
			TASK_COMPLEX_FLEE_ANY_MEANS = 927,
			TASK_COMPLEX_FLEE_SHOOTING = 928,
			TASK_COMPLEX_FOLLOW_PATROL_ROUTE = 931,
			TASK_COMPLEX_SEEK_ENTITY_AIMING = 933,
			TASK_COMPLEX_FOLLOW_PED_FOOTSTEPS = 936,
			TASK_COMPLEX_MOVE_FOLLOW_NAV_MESH_ROUTE = 942,
			TASK_SIMPLE_MOVE_GO_TO_POINT_ON_ROUTE = 943,
			TASK_COMPLEX_ESCAPE_BLAST = 944,
			TASK_COMPLEX_MOVE_GET_TO_POINT_CONTINUOUS = 945,
			TASK_COMPLEX_COP = 946,
			TASK_COMPLEX_SEARCH_FOR_PED_ON_FOOT = 947,
			TASK_COMPLEX_SEARCH_FOR_PED_IN_CAR = 948,
			TASK_COMPLEX_MOVE_WANDER = 949,
			TASK_COMPLEX_MOVE_BE_IN_FORMATION = 950,
			TASK_COMPLEX_MOVE_CROWD_AROUND_LOCATION = 951,
			TASK_COMPLEX_MOVE_CROSS_ROAD_AT_TRAFFIC_LIGHTS = 952,
			TASK_COMPLEX_MOVE_WAIT_FOR_TRAFFIC = 953,
			TASK_COMPLEX_MOVE_GO_TO_POINT_STAND_STILL_ACHIVE_HEADING = 955,
			TASK_COMPLEX_MOVE_RETURN_TO_ROUTE = 958,
			TASK_COMPLEX_MOVE_GO_TO_SHELTER_AND_WAIT = 959,
			TASK_COMPLEX_MOVE_GET_ON_TO_MAIN_NAV_MESH = 960,
			TASK_COMPLEX_MOVE_GO_TO_POINT_RELATIVE_TO_ENTITY_AND_STAND_STILL = 962,
			TASK_COMPLEX_COP_HELICOPTOR = 963,
			TASK_COMPLEX_HELICOPTOR_STRAFE = 964,
			TASK_COMPLEX_FLEE_AND_DRIVE = 966,
			TASK_COMPLEX_GET_OUT_OF_WATER = 967,
			TASK_COMPLEX_DESTROY_CAR = 1003,
			TASK_COMPLEX_DESTROY_CAR_ARMED = 1005,
			TASK_SIMPLE_THROW_PROJECTILE = 1018,
			TASK_COMPLEX_SEEK_COVER = 1036,
			TASK_COMPLEX_AIM_AND_THROW_PROJECTILE = 1038,
			TASK_SIMPLE_PLAYER_AIM_PROJECTILE = 1039,
			TASK_COMPLEX_GUN = 1040,
			TASK_SIMPLE_AIM_GUN = 1041,
			TASK_SIMPLE_FIRE_GUN = 1042,
			TASK_SIMPLE_RELOAD_GUN = 1043,
			TASK_COMPLEX_SLIDE_INTO_COVER = 1044,
			TASK_COMPLEX_PLAYER_IN_COVER = 1046,
			TASK_COMPLEX_GO_INTO_COVER = 1047,
			TASK_COMPLEX_COMBAT_CLOSEST_TARGET_IN_AREA = 1048,
			TASK_SIMPLE_NEW_GANG_DRIVE_BY = 1049,
			TASK_COMPLEX_COMBAT_ADDITIONAL_TASK = 1050,
			TASK_COMPLEX_NEW_USE_COVER = 1054,
			TASK_COMPLEX_THROW_PROJECTILE = 1058,
			TASK_COMPLEX_ARREST_PED = 1101,
			TASK_COMPLEX_GANG_HASSLE_PED = 1212,
			TASK_SIMPLE_MOVE_SWIM = 1304,
			TASK_COMPLEX_MOVE_ABOUT_INJURED = 1310,
			TASK_COMPLEX_REVIVE = 1311,
			TASK_COMPLEX_REACT = 1312,
			TASK_COMPLEX_COMBAT = 1900,
			TASK_COMPLEX_COMBAT_FIRE_SUBTASK = 1901,
			TASK_COMPLEX_COMBAT_ADVANCE_SUBTASK = 1902,
			TASK_COMPLEX_COMBAT_SEEK_COVER_SUBTASK = 1903,
			TASK_COMPLEX_COMBAT_RETREAT_SUBTASK = 1904,
			TASK_COMPLEX_COMBAT_CHARGE_SUBTASK = 1905,
			TASK_COMPLEX_COMBAT_INVESTIGATE_SUBTASK = 1906,
			TASK_COMPLEX_COMBAT_PULL_FROM_CAR_SUBTASK = 1907,
			TASK_COMPLEX_COMBAT_PERSUE_IN_CAR_SUBTASK = 1908,
			TASK_COMPLEX_COMBAT_BUST_PED = 1910,
			TASK_COMPLEX_COMBAT_EXECUTE_PED_SUBTASK = 1911,
			TASK_COMPLEX_COMBAT_FLANK_SUBTASK = 1913,
			TASK_COMPLEX_SET_AND_GUARD_AREA = 1932,
			TASK_COMPLEX_STAND_GUARD = 1933,
			TASK_COMPLEX_SEPERATE = 1934,
			TASK_SIMPLE_NM_RELAX = 2104,
			TASK_SIMPLE_NM_POSE = 2105,
			TASK_SIMPLE_NM_BRACE = 2106,
			TASK_SIMPLE_NM_SHOT = 2107,
			TASK_SIMPLE_NM_HIGH_FALL = 2108,
			TASK_SIMPLE_NM_BALANCE = 2109,
			TASK_SIMPLE_NM_EXPLOSION = 2110,
			TASK_SIMPLE_NM_ON_FIRE = 2111,
			TASK_SIMPLE_NM_SCRIPT_CONTROL = 2112,
			TASK_SIMPLE_NM_JUMP_ROLL_FROM_ROAD_VEHICLE = 2113,
			TASK_SIMPLE_NM_SIT = 2115,
			TASK_SIMPLE_BLEND_FROM_NM = 2117,
			TASK_COMPLEX_NM = 2118,
			TASK_TYPE_NONE = 9999
		};

		public enum class eHudColour
		{
			HUD_COLOUR_PURE_WHITE,
			HUD_COLOUR_WHITE,
			HUD_COLOUR_BLACK,
			HUD_COLOUR_GREY,
			HUD_COLOUR_RED,
			HUD_COLOUR_REDLIGHT,
			HUD_COLOUR_REDDARK,
			HUD_COLOUR_BLUE,
			HUD_COLOUR_BLUELIGHT,
			HUD_COLOUR_BLUEDARK,
			HUD_COLOUR_YELLOW,
			HUD_COLOUR_YELLOWLIGHT,
			HUD_COLOUR_YELLOWDARK,
			HUD_COLOUR_ORANGE,
			HUD_COLOUR_ORANGELIGHT,
			HUD_COLOUR_ORANGEDARK,
			HUD_COLOUR_GREEN,
			HUD_COLOUR_GREENLIGHT,
			HUD_COLOUR_GREENDARK,
			HUD_COLOUR_PURPLE,
			HUD_COLOUR_PURPLELIGHT,
			HUD_COLOUR_PURPLEDARK,
			HUD_COLOUR_PINK,
			HUD_COLOUR_STAR,
			HUD_COLOUR_STARLIGHT,
			HUD_COLOUR_STARDARK,
			HUD_COLOUR_NET_PLAYER1,
			HUD_COLOUR_NET_PLAYER2,
			HUD_COLOUR_NET_PLAYER3,
			HUD_COLOUR_NET_PLAYER4,
			HUD_COLOUR_NET_PLAYER5,
			HUD_COLOUR_NET_PLAYER6,
			HUD_COLOUR_NET_PLAYER7,
			HUD_COLOUR_NET_PLAYER8,
			HUD_COLOUR_NET_PLAYER9,
			HUD_COLOUR_NET_PLAYER10,
			HUD_COLOUR_NET_PLAYER11,
			HUD_COLOUR_NET_PLAYER12,
			HUD_COLOUR_NET_PLAYER13,
			HUD_COLOUR_NET_PLAYER14,
			HUD_COLOUR_NET_PLAYER15,
			HUD_COLOUR_NET_PLAYER16,
			HUD_COLOUR_NET_PLAYER17,
			HUD_COLOUR_NET_PLAYER18,
			HUD_COLOUR_NET_PLAYER19,
			HUD_COLOUR_NET_PLAYER20,
			HUD_COLOUR_NET_PLAYER21,
			HUD_COLOUR_NET_PLAYER22,
			HUD_COLOUR_NET_PLAYER23,
			HUD_COLOUR_NET_PLAYER24,
			HUD_COLOUR_NET_PLAYER25,
			HUD_COLOUR_NET_PLAYER26,
			HUD_COLOUR_NET_PLAYER27,
			HUD_COLOUR_NET_PLAYER28,
			HUD_COLOUR_NET_PLAYER29,
			HUD_COLOUR_NET_PLAYER30,
			HUD_COLOUR_NET_PLAYER31,
			HUD_COLOUR_NET_PLAYER32,
			HUD_COLOUR_SIMPLEBLIP_DEFAULT,
			HUD_COLOUR_MENU_BLUE,
			HUD_COLOUR_MENU_GREY_LIGHT,
			HUD_COLOUR_MENU_BLUE_EXTRA_DARK,
			HUD_COLOUR_MENU_YELLOW,
			HUD_COLOUR_MENU_YELLOW_DARK,
			HUD_COLOUR_MENU_GREEN,
			HUD_COLOUR_MENU_GREY,
			HUD_COLOUR_MENU_GREY_DARK,
			HUD_COLOUR_MENU_HIGHLIGHT,
			HUD_COLOUR_MENU_STANDARD,
			HUD_COLOUR_MENU_DIMMED,
			HUD_COLOUR_MENU_EXTRA_DIMMED,
			HUD_COLOUR_BRIEF_TITLE,
			HUD_COLOUR_MID_GREY_MP,

			// E1 & E2
			HUD_COLOUR_RADAR_HEALTH = HUD_COLOUR_STAR,
			HUD_COLOUR_RADAR_ARMOUR,
			HUD_COLOUR_RADAR_DAMAGE,
		};

		public enum class eFontScaling
		{
			/// <summary>
			/// A value between 0 and 20, where 20 equals full screen size
			/// </summary>
			FontSize,
			/// <summary>
			/// A value between 0 and 1, where 1 equals full screen size
			/// </summary>
			ScreenUnits,
			/// <summary>
			/// A value between 0 and the maximum screen resolution (check CGame.Resolution to get the size)
			/// </summary>
			Pixel,
		};

		public enum class eFontEffect
		{
			None,
			Shadow,
			Edge
		};

		public enum class eConsoleLogStyle
		{
			Default,
			Debug,
			Warning,
			Error
		};

		public enum class eLineOfSightFlags
		{
			STATIC_COLLISION = 2,
			BUILDINGS = 4,
			VEHICLES = 8,
			PEDS_BOUNDING_BOX = 32,
			PEDS_COLLISION = 64,
			OBJECTS = 128
		};

		public enum class eCamType
		{
			CAM_SKELETON = 0,
			CAM_FOLLOW_PED = 1,
			CAM_FOLLOW_VEHICLE = 2,
			CAM_INTERP = 3,
			CAM_SHAKE = 4,
			CAM_FINAL = 5,
			CAM_SCRIPT = 6,
			CAM_GAME = 7,
			CAM_TRANS = 8,
			CAM_AIM_WEAPON = 9,
			CAM_BUSTED = 10,
			CAM_PHOTO = 11,
			CAM_IDLE = 12,
			CAM_2_PLAYER = 13,
			CAM_SCRIPTED = 14,
			CAM_CUTSCENE = 15,
			CAM_WASTED = 16,
			CAM_1ST_PERSON = 17,
			CAM_2_PLAYER_VEH = 18,
			CAM_AIM_WEAPON_VEH = 19,
			CAM_VIEWPORTS = 20,
			CAM_HISTORY = 21,
			CAM_CINEMATIC = 22,
			CAM_CINEMATIC_HELI_CHASE = 23,
			CAM_CINEMATIC_CAM_MAN = 24,
			CAM_SPLINE = 25,
			CAM_CINEMATOGRAPHY = 26,
			CAM_FPS_WEAPON = 27,
			CAM_FIRE_TRUCK = 28,
			CAM_RADAR = 29,
			CAM_WEAPON_AIMING = 30,
			CAM_ANIMATED = 31,
			CAM_INTERMEZZO = 32,
			CAM_VIEW_SEQ = 33,
			CAM_VIEWFIND = 34,
			CAM_PLAYER_SETTINGS = 35,
			CAM_CINEMATIC_VEH_OFFSET = 36,
			CAM_REPLAY = 37,
			CAM_FREE = 38,
			CAM_DEBUG = 39,
			CAM_MARKET = 40,
			CAM_SECTOR = 41
		};

		public enum class eSettings
		{
			SETTING_AUTOSAVE = -0x10,
			SETTING_VIBRATION = -0x8,
			SETTING_INVERT_MOUSE = 0x0,
			SETTING_INVERT_RIGHT_STICK = 0x4,
			SETTING_AUTO_AIMING = 0x8,
			SETTING_AIM_SENSITIVITY = 0xC,
			SETTING_SNIPER_AIM = 0x10,
			SETTING_CONFIGURATION = 0x14,
			SETTING_BRIGHTNESS = 0x18,
			SETTING_CONTRAST = 0x1C,
			SETTING_SATURATION = 0x20,
			SETTING_SUBTITLES = 0x28,
			SETTING_HUD = 0x2C,
			SETTING_WEAPON_TARGET = 0x30,
			SETTING_GPS_ROUTE = 0x34,
			SETTING_HANDBRAKE_CAM = 0x38,
			SETTING_RADAR = 0x3C,
			SETTING_MUSIC_LEVEL_SP = 0x44,
			SETTING_MUSIC_LEVEL = 0x48,
			SETTING_SFX_LEVEL = 0x4C,
			SETTING_GPS_SPEECH = 0x5C,
			SETTING_LANGUAGE_1 = 0x68,
			SETTING_LANGUAGE_2 = 0x6C,
			SETTING_OUTPUT = 0x114,
			SETTING_VOICE_CHAT = 0x120,
			SETTING_NOISE_EFFECT = 0x20C,
			SETTING_MOUSE_SENSITIVITY = 0x210,
			SETTING_ALWAYS_STRAFE = 0x214,
			SETTING_MOUSE_AIM = 0x218,
			SETTING_MOUSE_WHEEL_SENSITIVITY = 0x21C,
			SETTING_VIDEO_MODE = 0x220,
			SETTING_ASPECT_RATIO = 0x228,
			SETTING_TEXTURE_QUALITY = 0x22C,
			SETTING_TEXTURE_FILTER_QUALITY = 0x230,
			SETTING_VIEW_DISTANCE = 0x234,
			SETTING_DETAIL_DISTANCE = 0x238,
			SETTING_VEHICLE_DENSITY = 0x23C,
			SETTING_DEFINITION = 0x240,
			SETTING_VSYNC = 0x244,
			SETTING_NIGHT_SHADOWS = 0x248,
			SETTING_SHADOW_QUALITY = 0x24C,
			SETTING_REFLECTION_RESOLUTION = 0x250,
			SETTING_WATER_QUALITY = 0x254,
			SETTING_CLIP_CAPTURE = 0x258,
			SETTING_ALWAYS_SPRINT = 0x25C,
			SETTING_CROUCH = 0x260,
			SETTING_AUTO_SCAN = 0x268,
			SETTING_INDEPENDENCE_FM_MODE = 0x26C,
			SETTING_MICROPHONE = 0x270,
			SETTING_ENABLE_DIRECTINPUT = 0x274,
			SETTING_HELICOPTER_MOUSE_CONTROLS = 0x278
		};

		public enum class eNewGetInVehicleType
		{
			/// <summary>
			/// Get into the passenger seat if the driver is friendly.
			/// </summary>
			GET_IN_NETWORK = -5,

			/// <summary>
			/// Trains will only work using this type but regular cars are unaffected.
			/// </summary>
			GET_IN_TRAIN = -6,

			/// <summary>
			/// The default.
			/// </summary>
			GET_IN_DEFAULT_PLAYER = -7
		};

		public enum class eMissionCompleteAudio : uint32_t
		{
			MISSION_COMPLETE_1 = 1,
			SMC_6 = 5,
			SMC_7 = 7,
			SMC_10 = 10,
			SMC_11 = 11,
			SMC_15 = 15,
			SMC_18 = 18,
			SMC_24 = 24,
			SMC_25 = 25,
			SMC_27 = 27,
			SMC_28 = 28,
			SMC_33 = 33,
			SMC_34 = 34,
			SMC_35 = 35,
			SMC_42 = 42,
			SMC_43 = 43,
			SMC_50 = 50,
			SMC_51 = 51,
			SMC_52 = 52,
			SMC_53 = 53,
			SMC_54 = 54,
			SMC_55 = 55,
			SMC_56 = 56,
			SMC_57 = 57,
			SMC_58 = 58,
			SMC_59 = 59,
			SMC_60 = 60,
			SMC_61 = 61,
			SMC_62 = 62,
			SMC_63 = 63,
			SMC_64 = 64,
			SMC_65 = 65,
			SMC_66 = 66,
			SMC_67 = 67,
			SMC_68 = 68,
			SMC_69 = 69,
			SMC_71 = 71
		};

		public enum class eRadarSprite
		{
			SPRITE_HIGHER,
			SPRITE_LEVEL,
			SPRITE_LOWER,
			SPRITE_OBJECTIVE_HIGHER,
			SPRITE_OBJECTIVE,
			SPRITE_OBJECTIVE_LOWER,
			SPRITE_CENTRE,
			SPRITE_NORTH,
			SPRITE_WAYPOINT,
			SPRITE_WEAPON_PISTOL,
			SPRITE_WEAPON_SHOTGUN,
			SPRITE_WEAPON_SMG,
			SPRITE_WEAPON_ASSAULT_RIFLE,
			SPRITE_WEAPON_ROCKET,
			SPRITE_WEAPON_GRENADES,
			SPRITE_WEAPON_MOLOTOV,
			SPRITE_WEAPON_SNIPER,
			SPRITE_WEAPON_BAT,
			SPRITE_WEAPON_KNIFE,
			SPRITE_WEAPON_HEALTH,
			SPRITE_WEAPON_ARMOUR,
			SPRITE_BURGERSHOT,
			SPRITE_CHICKEN,
			SPRITE_VLAD,
			SPRITE_INTERNET,
			SPRITE_MANNY,
			SPRITE_LITTLEJACOB,
			SPRITE_ROMAN,
			SPRITE_FAUSTIN,
			SPRITE_SAFEHOUSE,
			SPRITE_TAXI,
			SPRITE_BERNIECRANE,
			SPRITE_BRUCIE,
			SPRITE_CIA,
			SPRITE_DWAYNE,
			SPRITE_ELIZABETA,
			SPRITE_GAMBETTI,
			SPRITE_JIMMY,
			SPRITE_MCDERRICK,
			SPRITE_MCFRANCIS,
			SPRITE_MCGERRY,
			SPRITE_MCKATIE,
			SPRITE_MCPACKIE,
			SPRITE_PHILBELL,
			SPRITE_PLAYBOYX,
			SPRITE_RAYBOCCINO,
			SPRITE_8BALL,
			SPRITE_BAR,
			SPRITE_BOATTOUR,
			SPRITE_BOWLING,
			SPRITE_CLOTHES,
			SPRITE_CLUB,
			SPRITE_DARTS,
			SPRITE_DWAYNE_RED,
			SPRITE_GIRLFRIEND,
			SPRITE_PLAYBOYX_RED,
			SPRITE_HELITOUR,
			SPRITE_RESTAURANT,
			SPRITE_STATION,
			SPRITE_WEAPONS,
			SPRITE_POLICE,
			SPRITE_FIRE,
			SPRITE_HOSPITAL,
			SPRITE_MALE,
			SPRITE_FEMALE,
			SPRITE_RACEFLAG,
			SPRITE_STRIPCLUB,
			SPRITE_EMPTY,
			SPRITE_POLICE_CHASE,
			SPRITE_DIMITRI,
			SPRITE_COMEDY,
			SPRITE_CABARET,
			SPRITE_RANSOM,
			SPRITE_POLICE_HELI,
			SPRITE_MICHELLE,
			SPRITE_SPRAYSHOP,
			SPRITE_ASSASSIN,
			SPRITE_SNAKE,
			SPRITE_DEAL,
			SPRITE_CAR,
			SPRITE_LAWYER,
			SPRITE_CUP,
			SPRITE_MULTIPLAYER,
			SPRITE_STATION_3,
			SPRITE_STATION_8,
			SPRITE_STATION_A,
			SPRITE_STATION_B,
			SPRITE_STATION_C,
			SPRITE_STATION_E,
			SPRITE_STATION_J,
			SPRITE_STATION_K,
			SPRITE_CARWASH,
			SPRITE_UNITED_LIBERTY_PAPER,
			SPRITE_WEAPON_UP,
			SPRITE_WEAPON_DOWN,
			SPRITE_EPISODE_BLIP_1,
			SPRITE_EPISODE_BLIP_2,
			SPRITE_EPISODE_BLIP_3,
			SPRITE_EPISODE_BLIP_4,
			SPRITE_EPISODE_BLIP_5,
			SPRITE_EPISODE_BLIP_6,
			SPRITE_EPISODE_BLIP_7,
			SPRITE_EPISODE_BLIP_8,
			SPRITE_EPISODE_BLIP_9,
			SPRITE_EPISODE_BLIP_10,
			SPRITE_EPISODE_BLIP_11,
			SPRITE_EPISODE_BLIP_12,
			SPRITE_EPISODE_BLIP_13,
			SPRITE_EPISODE_BLIP_14,
			SPRITE_EPISODE_BLIP_15,
			SPRITE_ARMWRESTLING,
			SPRITE_ROADRAGE,
			SPRITE_CARDGAME,
			SPRITE_AIRHOCKEY,
			SPRITE_GANGWAR,
			SPRITE_WEAPON_POOLCUE,
			SPRITE_WEAPON_PIPEBOMB,
			SPRITE_WEAPON_GRENADELAUNCHER,
			SPRITE_TERRY,
			SPRITE_CLAY,
			SPRITE_TERRITORY_1,
			SPRITE_TERRITORY_2,
			SPRITE_TERRITORY_3,
			SPRITE_TERRITORY_4,
			SPRITE_TERRITORY_5,
			SPRITE_TERRITORY_6,
			SPRITE_MOTORCYCLE,
			SPRITE_JIMSWEAPON,
			SPRITE_WEAPON_STICKYBOMB
		};

		public enum class eVigilanteCrimeType
		{
			ResistingArrest = 0,
			GrandTheftAuto = 1,
			ArmedAndDangerous = 2,
			DriveByActivity = 4,
			DrugDeal = 5,
			GangRelatedDisturbance = 6
		};

		public enum class eNaturalMotionMessageID : int
		{
			nm000_stopAllBehaviours = 0,
			nm008_bodyRelax = 8,
			nm014_configureBalance = 14,
			nm023_defineAttachedObject = 23,
			nm028_setStiffness = 28,
			nm041_bodyWrithe = 41,
			nm059_armsWindmillAdaptive = 59,
			nm067_pedalLegs = 67,
			nm079_bodyBalance = 79,
			nm114_leanInDirection = 114,
			nm119_leanToPosition = 119,
			nm124_leanTowardsObject = 124,
			nm130_braceForImpact = 130,
			nm145_upperBodyFlinch = 145,
			nm161_grab = 161,
			nm189_catchFall = 189,
			nm198_shot = 198,
			nm234_shotRelax = 234,
			nm237_headLook = 237,
			nm246_highFall = 246,
			nm267_stayUpright = 267,
			nm270_rollDownStairs = 270,
			nm289_fallOverWall = 289,
			nm299_pointArm = 299,
		};

		public enum class eNaturalMotionStringID : int
		{
			nm000_stopAllBehaviours, //FUNC
			nm001,
			nm002_start,
			nm003_activePose,
			nm004,
			nm005_mask,
			nm006_incomingTransforms,
			nm007,

			nm008_bodyRelax, //FUNC
			nm009,
			nm010_relaxation,
			nm011_mask,
			nm012_holdPose,
			nm013_damping,

			nm014_configureBalance, //FUNC
			nm015,
			nm016_stepHeight,
			nm017_legStiffness,
			nm018_taperKneeStrength,
			nm019_balanceAbortThreshold,
			nm020_stepClampScale,
			nm021_configureBalanceReset,
			nm022,

			nm023_defineAttachedObject, //FUNC
			nm024,
			nm025_partIndex,
			nm026_worldPos,
			nm027_objectMass,

			nm028_setStiffness, //FUNC
			nm029,
			nm030_mask,
			nm031_bodyStiffness,
			nm032_damping,
			nm033_bodyRollUp,
			nm034_Roll_Up,
			nm035_mask,
			nm036_stiffness,
			nm037_legPush,
			nm038_armReachAmount,
			nm039_useArmToSlowDown,
			nm040_asymmetricalLegs,

			nm041_bodyWrithe, //FUNC
			nm042,
			nm043_armStiffness,
			nm044_legStiffness,
			nm045_backStiffness,
			nm046_legPeriod,
			nm047_armPeriod,
			nm048_backPeriod,
			nm049_legDamping,
			nm050_armDamping,
			nm051_backDamping,
			nm052_legAmplitude,
			nm053_armAmplitude,
			nm054_backAmplitude,
			nm055_kneeAmplitude,
			nm056_elbowAmplitude,
			nm057_mask,
			nm058_rollOverFlag,

			nm059_armsWindmillAdaptive, //FUNC
			nm060,
			nm061_armStiffness,
			nm062_bodyStiffness,
			nm063_period,
			nm064_amplitude,
			nm065_phase,
			nm066_disableOnImpact, //true

			nm067_pedalLegs, //FUNC
			nm068,
			nm069_backPedal,
			nm070_legStiffness,
			nm071_pedalLeftLeg,
			nm072_pedalRightLeg,
			nm073_radius,
			nm074_angularSpeed,
			nm075_pedalOffset,
			nm076_speedAsymmetry,
			nm077_adaptivePedal4Dragging,
			nm078_angSpeedMultiplier4Dragging,

			nm079_bodyBalance, //FUNC
			nm080_balance,
			nm081_bodyStiffness, // 8.4
			nm082_damping,	// 0.7
			nm083_elbow, // 1.95
			nm084_shoulder, // 1.4
			nm085_maxSteps, // 65535
			nm086_useHeadLook,
			nm087_headLookPos,
			nm088_headLookInstanceIndex,
			nm089_headLookAlwaysTimeout, // 8.7
			nm090_somersaultAngle,
			nm091_somersaultAngleThreshold, // 0.1
			nm092_sideSomersaultAngle,
			nm093_sideSomersaultAngleThreshold, // 0.1
			nm094_returningToBalanceArmsOut, // 1.0
			nm095_armsOutOnPush, // True
			nm096_armsOutStraightenElbows,
			nm097_armsOutMinLean2,
			nm098_bodyTurnTimeout,		// 0.6
			nm099_angVelMultiplier,
			nm100_angVelThreshold,
			nm101_armsOutOnPushMultiplier, // 0.8
			nm102_armsOutOnPushTimeout, // 999.0
			nm103_useBodyTurn,
			nm104_elbowAngleOnContact,
			nm105_bendElbowsTime,
			nm106_bendElbowsGait, // -0.3
			nm107_headLookAtVelProb,
			nm108_turnOffProb,		// 0.0
			nm109_turn2VelProb,		// 0.2
			nm110_turnAwayProb,		// 0.0
			nm111_turnLeftProb,		// 0.1
			nm112_turnRightProb,		// 0.1
			nm113_turn2TargetProb,	// 0.6

			nm114_leanInDirection, //FUNC
			nm115,
			nm116_dir,
			nm117_leanAmount,
			nm118_applyAsForce,

			nm119_leanToPosition, //FUNC
			nm120,
			nm121_pos,
			nm122_leanAmount,
			nm123_applyAsForce,

			nm124_leanTowardsObject, //FUNC
			nm125,
			nm126_offset,
			nm127_leanAmount,
			nm128_instanceIndex,
			nm129_applyAsForce,

			nm130_braceForImpact, //FUNC
			nm131,
			nm132_pos,
			nm133_look,
			nm134_instanceIndex,
			nm135_braceDistance,
			nm136_reachAbsorbtionTime,
			nm137_targetPredictionTime,
			nm138_bodyStiffness,
			nm139_grabDontLetGo,
			nm140_grabStrength,
			nm141_grabDistance,
			nm142_grabReachAngle,
			nm143_grabHoldTimer,
			nm144_legStiffness,

			nm145_upperBodyFlinch, //FUNC
			nm146,
			nm147_pos,
			nm148_leftHanded,
			nm149_rightHanded,
			nm150_handDistanceVertical,
			nm151_handDistanceLeftRight,
			nm152_handDistanceFrontBack,
			nm153_bodyStiffness,
			nm154_bodyDamping,
			nm155_backBendAmount,
			nm156_useLeftArm,
			nm157_useRightArm,
			nm158_noiseScale,
			nm159_newHit,
			nm160_turnTowards,

			nm161_grab, //FUNC
			nm162_RightArmGrab,
			nm163_bodyStiffness,
			nm164_grabStrength,
			nm165_pos1,
			nm166_pos2,
			nm167_pos3,
			nm168_pos4,
			nm169_normalL,
			nm170_normalR,
			nm171_linegrab,
			nm172_surfaceGrab,
			nm173_justbrace,
			nm174_tryToPullUp,
			nm175_useLeft,
			nm176_useRight,
			nm177_instanceIndex,
			nm178_dontLetGo,
			nm179_grabDist,
			nm180_reachAngle,
			nm181_oneSideReachAngle,
			nm182_pullUpStrengthLeft,
			nm183_pullUpStrengthRight,
			nm184_pullUpTime,
			nm185_grabHoldMaxTimer,
			nm186_instancePartIndex,
			nm187,
			nm188_LeftArmGrab,

			nm189_catchFall, //FUNC
			nm190_Catch_Fall_2,
			nm191_legsStiffness,
			nm192_armsStiffness,
			nm193_torsoStiffness,
			nm194_backwardsMinArmOffset,
			nm195_forwardMaxArmOffset,
			nm196_zAxisSpinReduction,
			nm197_useHeadLook,

			nm198_shot, //FUNC
			nm199_Shot,
			nm200_bodyStiffness,
			nm201_bodyPart,
			nm202_crouching,
			nm203_reachForWound, // true
			nm204_fling,
			nm205_chickenArms,
			nm206_grabHoldTime,
			nm207_maxSteps,
			nm208_loosenessAmount,
			nm209_stableHandsAndNeck,
			nm210_useHeadLook,
			nm211_hitPoint,
			nm212_bulletVel,
			nm213_normal,
			nm214_headLook,
			nm215_timeBeforeReachForWound, // 0.1
			nm216_timeBeforeCollapseWoundLeg, // 2.0
			nm217_spinePainTime,
			nm218_spinePainMultiplier,
			nm219_spinePainTwistMultiplier,
			nm220_useCatchFallOnFall,
			nm221_headLookAtWoundMinTimer,
			nm222_headLookAtWoundMaxTimer,
			nm223_headLookAtHeadPosMinTimer,
			nm224_headLookAtHeadPosMaxTimer,
			nm225_melee,
			nm226_addShockSpin,
			nm227_randomizeShockSpinDirection,
			nm228_alwaysAddShockSpin,
			nm229_shockSpinMin,
			nm230_shockSpinMax,
			nm231_shockSpinLiftForceMult,
			nm232_shockSpinDecayMult,
			nm233_shockSpinScalePerComponent,

			nm234_shotRelax, //FUNC
			nm235,
			nm236_relaxPeriod,

			nm237_headLook, //FUNC
			nm238,
			nm239_damping,
			nm240_stiffness,
			nm241_instanceIndex,
			nm242_vel,
			nm243_pos,
			nm244_alwaysLook,
			nm245_alwaysEyesHorizontal,

			nm246_highFall,
			nm247_HighFall,
			nm248_bodyStiffness,
			nm249_bodydamping,
			nm250_pdStrength,
			nm251_crashOrLandCutOff,
			nm252_landCutOffVelocity,
			nm253_catchfalltime,
			nm254_armsUp,
			nm255_legRadius,
			nm256_legAngSpeed,
			nm257_armPeriod,
			nm258_armAmplitude,
			nm259_fowardRoll,
			nm260_aimAngleBase,
			nm261_sideD,
			nm262_fowardOffsetOfLegIK,
			nm263_fowardVelRotation,
			nm264_orientateBodyToFallDirection,
			nm265_useZeroPose,
			nm266_ignorWorldCollisions,

			nm267_stayUpright, //FUNC
			nm268,
			nm269_stiffness,

			nm270_rollDownStairs, //FUNC
			nm271,
			nm272_stiffness,
			nm273_damping,
			nm274_forcemag,
			nm275_asymmetry,
			nm276_m_useArmToSlowDown,
			nm277_useZeroPose,
			nm278_spinWhenInAir,
			nm279_m_legPush,
			nm280_armReachLength,
			nm281_m_armReachAmount,
			nm282_tryToAvoidHeadbuttingGround,
			nm283_useCustomRollDir,
			nm284_customRollDir,
			nm285_stiffnessDecayTime,
			nm286_stiffnessDecayTarget,
			nm287_asymmetricalLegs,
			nm288_zAxisSpinReduction,

			nm289_fallOverWall, //FUNC
			nm290,
			nm291_bodyStiffness,
			nm292_damping,
			nm293_magOfForce,
			nm294_maxDistanceFromPelToHitPoint,
			nm295_useSpecifiedPoint,
			nm296_fallOverPoint,
			nm297_fallOverEdge,
			nm298_bodyTwist,

			nm299_pointArm, //FUNC
			nm300,
			nm301_target,
			nm302_twist,
			nm303_armStraightness,
			nm304_useLeftArm,
			nm305_armStiffness,
			nm306_armDamping,
			nm307_instanceIndex,
			nm308_pointSwingLimit,
			nm309_useZeroPoseWhenNotPointing,
		};

		public enum class ePhoneState : uint32_t
		{
			GAME_MODE_DEATHMATCH = 0,
			GAME_MODE_TEAM_DEATHMATCH = 1,
			GAME_MODE_MAFIYA_WORK = 2,
			GAME_MODE_TEAM_MAFIYA_WORK = 3,
			GAME_MODE_TEAM_CAR_JACK_CITY = 4,
			GAME_MODE_CAR_JACK_CITY = 5,
			GAME_MODE_RACE = 6,
			GAME_MODE_GTA_RACE = 7,
			GAME_MODE_PARTY_MODE = 8,
			GAME_MODE_UNKNOWN_9 = 9,
			GAME_MODE_COPS_AND_CROOKS = 10,
			GAME_MODE_UNKNOWN_11 = 11,
			GAME_MODE_TURF_WAR = 12,
			GAME_MODE_DEAL_BREAKER = 13,
			GAME_MODE_HANGMANS_NOOSE = 14,
			GAME_MODE_BOMB_DA_BASE_II = 15,

			GAME_MODE_FREE_MODE = 16,

			// TBoGT
			GAME_MODE_TBOGT_DEATHMATCH = 26,
			GAME_MODE_TBOGT_TEAM_DEATHMATCH = 27,
			GAME_MODE_TBOGT_RACE = 28,
			GAME_MODE_TBOGT_GTA_RACE = 29,

			// TLaD
			GAME_MODE_TLAD_DEATHMATCH = 24,
			GAME_MODE_TLAD_TEAM_DEATHMATCH = 21,
			GAME_MODE_TLAD_RACE = 20,
			GAME_MODE_TLAD_CLUB_BUSINESS = 19,
			GAME_MODE_TLAD_LONE_WOLF_BIKER = 23,
			GAME_MODE_TLAD_CHOPPER_VS_CHOPPER = 17,
			GAME_MODE_TLAD_WITNESS_PROTECTION = 18,
			GAME_MODE_TLAD_OWN_THE_CITY = 22,

			Hidden = 1000,
			Hiding = 1001,

			StartMenu = 1002,
			KeypadMenu = 1003,
			CallingNumber = 1005,
			CalledNumberBusy = 1007,
			CalledNumberConnected = 1009,

			MainMenu = 1011,

			PhonebookMenu = 1012,
			PhonebookContactOptions = 1013,

			MessagesMenu = 1014,
			OpenedMessageMenu = 1015,
			OpenedMessageOptionsMenu = 1016,

			OrganizerMenu = 1017,

			MultiplayerStartGameConfirmMessageMenu = 1036,
			MultiplayerNoGFWLConnectMessageMenu = 1041,
			MultiplayerMenu = 1047,
			MultiplayerGameModeSelectionMenu = 1049,
			MultiplayerNetworkTypeSelectionMenu = 1050,
			MultiplayerNetworkModeMenu = 1052,
			MultiplayerNetworkPrivateSlotsMenu = 1053,

			OptionsMenu = 1026,
			OptionsRingtypeMenu = 1027,
			OptionsRingtoneMenu = 1028,
			OptionsSleepModeConfirmMessageMenu = 1030,

			VideoEditorConfirmMessageMenu = 1032,

			CheatsMenu = 1035,
		};

		public enum class eLightType : uint32_t
		{
			/// <summary>
			/// A point light. They are everywhere!
			/// </summary>
			Point = 0x0,
			/// <summary>
			/// A spot light.
			/// </summary>
			Spot = 0x2,
			/// <summary>
			/// Unknown for now. Mostly appears on entities like the player or vehicles. Ambient occlusion?
			/// </summary>
			Unk1 = 0x3
		};

		[System::FlagsAttribute]
		public enum class eLightFlags : uint32_t
		{
			/// <summary>
			/// This i can spot on *almost* every light so far. Not quite sure what this is for tho.
			/// </summary>
			Unk1 = 1 << 0, // 1
			/// <summary>
			/// Unknown for now.
			/// </summary>
			Unk2 = 1 << 1, // 2
			/// <summary>
			/// This flag makes the light cast a shadow!
			/// </summary>
			CastShadow = 1 << 2, // 4
			/// <summary>
			/// This flag makes the light volumetric!
			/// </summary>
			DrawVolume = 1 << 3, // 8
			/// <summary>
			/// Pretty sure this is a flag for Flickering/Buzzing light. This is quite hard to see actually.
			/// </summary>
			Buzzing = 1 << 4, // 16
			/// <summary>
			/// Interior only? Only spotted on lights that where indoors. Tho this flag is also on street lights combined with flag 64 (ExteriorOnly).
			/// </summary>
			InteriorOnly = 1 << 5, // 32
			/// <summary>
			/// Exterior only? This i can also spot on *almost* every light so far that is outside. Entities like the player and vehicles also have this flag, when entering an interior, the light with this flag goes away. Must be exterior only!
			/// </summary>
			ExteriorOnly = 1 << 6, // 64
			/// <summary>
			/// Never actually seen being used.
			/// </summary>
			Unk3 = 1 << 7, // 128
			/// <summary>
			/// This i can spot on vehicle lights (headlights, brake lights, indicator lights and sirens).
			/// </summary>
			Vehicle = 1 << 8, // 256
			/// <summary>
			/// This i can spot on traffic lights
			/// </summary>
			TrafficLight = 1 << 9 // 512
		};

		public enum class eTimeCycleParam
		{
			Ambient0Color,
			Ambient1Color,
			DirLightColor,
			DirLightMultiplier,
			Ambient0Multiplier,
			Ambient1Multiplier,
			AOStrength,
			PedAOStrength,
			RimLightingMultiplier,
			SkyLightMultiplier,
			DirLightSpecMultiplier,
			SkyBottomColorFogDensity,
			SunCore,
			CoronaBrightness,
			CoronaSize,
			DistantCoronaBrightness,
			DistantCoronaSize,
			FarClip,
			FogStart,
			DOFStart,
			NearDOFBlur,
			FarDOFBlur,
			LowCloudsColor,
			BottomCloudsColor,
			Water,
			WaterReflectionMultiplier,
			ParticleBrightness,
			Exposure,
			BloomThreshold,
			MidGrayValue,
			BloomIntensity,
			ColorCorrection,
			ColorAdd,
			Desaturation,
			Contrast,
			Gamma,
			DesaturationFar,
			ContrastFar,
			GammaFar,
			DepthFxNear,
			DepthFxFar,
			LumMin,
			LumMax,
			LumDelay,
			CloudAlpha,
			UnusedD0,
			Temperature,
			GlobalReflectionMultiplier,
			UnusedDC,
			SkyColor,
			UnusedEC,
			SkyHorizonColor,
			UnusedFC,
			SkyEastHorizonColor,
			Unused10C,
			Cloud1Color,
			Unknown11C,
			SkyHorizonHeight,
			SkyHorizonBrightness,
			SunAxisX,
			SunAxisY,
			Cloud2Color,
			Unused13C,
			Cloud2ShadowStrength,
			Cloud2Threshold,
			Cloud2Bias1,
			Cloud2Scale,
			CloudInScatteringRange,
			Cloud2Bias2,
			DetailNoiseScale,
			DetailNoiseMultiplier,
			Cloud2Offset,
			CloudWarp,
			CloudsFadeOut,
			Cloud1Bias,
			Cloud1Detail,
			Cloud1Threshold,
			Cloud1Height,
			Unused17C,
			Cloud3Color,
			Unused18C,
			Unknown190,
			SunColor,
			Unused1AC,
			CloudsBrightness,
			DetailNoiseOffset,
			StarsBrightness,
			VisibleStars,
			MoonBrightness,
			MoonColor,
			Unused1DC,
			MoonGlow,
			MoonParam3,
			SunCenterStart,
			SunCenterEnd,
			SunSize,
			Unknown200,
			SkyBrightness,
			Unused208,
			FilmGrain,
		};

		public enum class eTrafficLightState
		{
			GREEN,
			YELLOW,
			RED,
			DISABLED,
		};

		/// <summary>
		/// A bunch of different results.
		/// </summary>
		public enum class eResult : unsigned long
		{
			/// <summary>
			/// All good!
			/// </summary>
			OK,
			/// <summary>
			/// Something unknown happened.
			/// </summary>
			Unknown,
			/// <summary>
			/// The given data is invalid.
			/// </summary>
			InvalidData,
			/// <summary>
			/// The given is invalid.
			/// </summary>
			InvalidName,
			/// <summary>
			/// ImGui is not initialized.
			/// </summary>
			ImGuiNotInitialized,
			/// <summary>
			/// Something is already added, a function already completed or whatever.
			/// </summary>
			Already,

			// D3DERR
			D3DERR_NotAvailable = D3DERR_NOTAVAILABLE,
			D3DERR_OutOfVideomemory = D3DERR_OUTOFVIDEOMEMORY,
			D3DERR_InvalidCall = D3DERR_INVALIDCALL,
			D3DXERR_InvalidData = _D3DXERR::D3DXERR_INVALIDDATA,
			OutOfMemory = E_OUTOFMEMORY,
		};

		// MinHook
		/// <summary>
		/// MinHook Error Codes
		/// </summary>
		public enum class eMinHookStatus
		{
			/// <summary>
			/// Unknown error. Should never be returned.
			/// </summary>
			MH_UNKNOWN = -1,

			/// <summary>
			/// Successful.
			/// </summary>
			MH_OK = 0,

			/// <summary>
			/// MinHook is already initialized.
			/// </summary>
			MH_ERROR_ALREADY_INITIALIZED,

			/// <summary>
			/// MinHook is not initialized yet, or already uninitialized.
			/// </summary>
			MH_ERROR_NOT_INITIALIZED,

			/// <summary>
			/// The hook for the specified target function is already created.
			/// </summary>
			MH_ERROR_ALREADY_CREATED,

			/// <summary>
			/// The hook for the specified target function is not created yet.
			/// </summary>
			MH_ERROR_NOT_CREATED,

			/// <summary>
			/// The hook for the specified target function is already enabled.
			/// </summary>
			MH_ERROR_ENABLED,

			/// <summary>
			/// The hook for the specified target function is not enabled yet, or already disabled.
			/// </summary>
			MH_ERROR_DISABLED,

			/// <summary>
			/// The specified pointer is invalid. It points the address of non-allocated and/or non-executable region.
			/// </summary>
			MH_ERROR_NOT_EXECUTABLE,

			/// <summary>
			/// The specified target function cannot be hooked.
			/// </summary>
			MH_ERROR_UNSUPPORTED_FUNCTION,

			/// <summary>
			/// Failed to allocate memory.
			/// </summary>
			MH_ERROR_MEMORY_ALLOC,

			/// <summary>
			/// Failed to change the memory protection.
			/// </summary>
			MH_ERROR_MEMORY_PROTECT,

			/// <summary>
			/// The specified module is not loaded.
			/// </summary>
			MH_ERROR_MODULE_NOT_FOUND,

			/// <summary>
			/// The specified function is not found.
			/// </summary>
			MH_ERROR_FUNCTION_NOT_FOUND
		};

	}
}