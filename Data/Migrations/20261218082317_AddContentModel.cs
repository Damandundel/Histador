using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Histador.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddContentModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Countries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    IsoNumeric = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    IsoAlpha2 = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameBg = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Lessons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Slug = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    WorldWeight = table.Column<int>(type: "int", nullable: false),
                    EstimatedMinutes = table.Column<int>(type: "int", nullable: false),
                    Era = table.Column<int>(type: "int", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TitleEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TitleBg = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SummaryEn = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    SummaryBg = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Sources = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lessons", x => x.Id);
                    table.CheckConstraint("CK_Lesson_WorldWeight", "[WorldWeight] BETWEEN 1 AND 100");
                });

            migrationBuilder.CreateTable(
                name: "LessonCards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LessonId = table.Column<int>(type: "int", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BodyEn = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BodyBg = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonCards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonCards_Lessons_LessonId",
                        column: x => x.LessonId,
                        principalTable: "Lessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LessonCountry",
                columns: table => new
                {
                    CountriesId = table.Column<int>(type: "int", nullable: false),
                    LessonId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonCountry", x => new { x.CountriesId, x.LessonId });
                    table.ForeignKey(
                        name: "FK_LessonCountry_Countries_CountriesId",
                        column: x => x.CountriesId,
                        principalTable: "Countries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LessonCountry_Lessons_LessonId",
                        column: x => x.LessonId,
                        principalTable: "Lessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Questions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LessonId = table.Column<int>(type: "int", nullable: true),
                    Type = table.Column<int>(type: "int", nullable: false),
                    UseInQuiz = table.Column<bool>(type: "bit", nullable: false),
                    UseInDuel = table.Column<bool>(type: "bit", nullable: false),
                    CorrectYear = table.Column<int>(type: "int", nullable: true),
                    TextEn = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TextBg = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Questions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Questions_Lessons_LessonId",
                        column: x => x.LessonId,
                        principalTable: "Lessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuizAttempts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LessonId = table.Column<int>(type: "int", nullable: false),
                    Grade = table.Column<int>(type: "int", nullable: false),
                    Mistakes = table.Column<int>(type: "int", nullable: false),
                    TakenAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuizAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuizAttempts_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuizAttempts_Lessons_LessonId",
                        column: x => x.LessonId,
                        principalTable: "Lessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserLessonProgress",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LessonId = table.Column<int>(type: "int", nullable: false),
                    LastCardIndex = table.Column<int>(type: "int", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BestGrade = table.Column<int>(type: "int", nullable: true),
                    PerfectAwarded = table.Column<bool>(type: "bit", nullable: false),
                    LessonCompletedSinceLastQuiz = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserLessonProgress", x => new { x.UserId, x.LessonId });
                    table.ForeignKey(
                        name: "FK_UserLessonProgress_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserLessonProgress_Lessons_LessonId",
                        column: x => x.LessonId,
                        principalTable: "Lessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AnswerOptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuestionId = table.Column<int>(type: "int", nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    TextEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TextBg = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnswerOptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnswerOptions_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Countries",
                columns: new[] { "Id", "IsoAlpha2", "IsoNumeric", "NameBg", "NameEn" },
                values: new object[,]
                {
                    { 4, "AF", "004", "Афганистан", "Afghanistan" },
                    { 8, "AL", "008", "Албания", "Albania" },
                    { 10, "AQ", "010", "Антарктика", "Antarctica" },
                    { 12, "DZ", "012", "Алжир", "Algeria" },
                    { 16, "AS", "016", "Американска Самоа", "American Samoa" },
                    { 20, "AD", "020", "Андора", "Andorra" },
                    { 24, "AO", "024", "Ангола", "Angola" },
                    { 28, "AG", "028", "Антигуа и Барбуда", "Antigua & Barbuda" },
                    { 31, "AZ", "031", "Азербайджан", "Azerbaijan" },
                    { 32, "AR", "032", "Аржентина", "Argentina" },
                    { 36, "AU", "036", "Австралия", "Australia" },
                    { 40, "AT", "040", "Австрия", "Austria" },
                    { 44, "BS", "044", "Бахамски острови", "Bahamas" },
                    { 48, "BH", "048", "Бахрейн", "Bahrain" },
                    { 50, "BD", "050", "Бангладеш", "Bangladesh" },
                    { 51, "AM", "051", "Армения", "Armenia" },
                    { 52, "BB", "052", "Барбадос", "Barbados" },
                    { 56, "BE", "056", "Белгия", "Belgium" },
                    { 60, "BM", "060", "Бермудски острови", "Bermuda" },
                    { 64, "BT", "064", "Бутан", "Bhutan" },
                    { 68, "BO", "068", "Боливия", "Bolivia" },
                    { 70, "BA", "070", "Босна и Херцеговина", "Bosnia & Herzegovina" },
                    { 72, "BW", "072", "Ботсвана", "Botswana" },
                    { 76, "BR", "076", "Бразилия", "Brazil" },
                    { 84, "BZ", "084", "Белиз", "Belize" },
                    { 86, "IO", "086", "Британска територия в Индийския океан", "British Indian Ocean Territory" },
                    { 90, "SB", "090", "Соломонови острови", "Solomon Islands" },
                    { 92, "VG", "092", "Британски Вирджински острови", "British Virgin Islands" },
                    { 96, "BN", "096", "Бруней Даруссалам", "Brunei" },
                    { 100, "BG", "100", "България", "Bulgaria" },
                    { 104, "MM", "104", "Мианмар (Бирма)", "Myanmar" },
                    { 108, "BI", "108", "Бурунди", "Burundi" },
                    { 112, "BY", "112", "Беларус", "Belarus" },
                    { 116, "KH", "116", "Камбоджа", "Cambodia" },
                    { 120, "CM", "120", "Камерун", "Cameroon" },
                    { 124, "CA", "124", "Канада", "Canada" },
                    { 132, "CV", "132", "Кабо Верде", "Cabo Verde" },
                    { 136, "KY", "136", "Кайманови острови", "Cayman Islands" },
                    { 140, "CF", "140", "Централноафриканска република", "Central African Republic" },
                    { 144, "LK", "144", "Шри Ланка", "Sri Lanka" },
                    { 148, "TD", "148", "Чад", "Chad" },
                    { 152, "CL", "152", "Чили", "Chile" },
                    { 156, "CN", "156", "Китай", "China" },
                    { 158, "TW", "158", "Тайван", "Taiwan" },
                    { 170, "CO", "170", "Колумбия", "Colombia" },
                    { 174, "KM", "174", "Коморски острови", "Comoros" },
                    { 178, "CG", "178", "Конго (Бразавил)", "Congo" },
                    { 180, "CD", "180", "Конго (Киншаса)", "Congo (DRC)" },
                    { 184, "CK", "184", "острови Кук", "Cook Islands" },
                    { 188, "CR", "188", "Коста Рика", "Costa Rica" },
                    { 191, "HR", "191", "Хърватия", "Croatia" },
                    { 192, "CU", "192", "Куба", "Cuba" },
                    { 196, "CY", "196", "Кипър", "Cyprus" },
                    { 203, "CZ", "203", "Чехия", "Czechia" },
                    { 204, "BJ", "204", "Бенин", "Benin" },
                    { 208, "DK", "208", "Дания", "Denmark" },
                    { 212, "DM", "212", "Доминика", "Dominica" },
                    { 214, "DO", "214", "Доминиканска република", "Dominican Republic" },
                    { 218, "EC", "218", "Еквадор", "Ecuador" },
                    { 222, "SV", "222", "Салвадор", "El Salvador" },
                    { 226, "GQ", "226", "Екваториална Гвинея", "Equatorial Guinea" },
                    { 231, "ET", "231", "Етиопия", "Ethiopia" },
                    { 232, "ER", "232", "Еритрея", "Eritrea" },
                    { 233, "EE", "233", "Естония", "Estonia" },
                    { 234, "FO", "234", "Фарьорски острови", "Faroe Islands" },
                    { 238, "FK", "238", "Фолкландски острови", "Falkland Islands" },
                    { 239, "GS", "239", "Южна Джорджия и Южни Сандвичеви острови", "South Georgia & South Sandwich Islands" },
                    { 242, "FJ", "242", "Фиджи", "Fiji" },
                    { 246, "FI", "246", "Финландия", "Finland" },
                    { 248, "AX", "248", "Оландски острови", "Åland Islands" },
                    { 250, "FR", "250", "Франция", "France" },
                    { 258, "PF", "258", "Френска Полинезия", "French Polynesia" },
                    { 260, "TF", "260", "Френски южни територии", "French Southern Territories" },
                    { 262, "DJ", "262", "Джибути", "Djibouti" },
                    { 266, "GA", "266", "Габон", "Gabon" },
                    { 268, "GE", "268", "Грузия", "Georgia" },
                    { 270, "GM", "270", "Гамбия", "Gambia" },
                    { 275, "PS", "275", "Палестинска автономия", "Palestinian Authority" },
                    { 276, "DE", "276", "Германия", "Germany" },
                    { 288, "GH", "288", "Гана", "Ghana" },
                    { 296, "KI", "296", "Кирибати", "Kiribati" },
                    { 300, "GR", "300", "Гърция", "Greece" },
                    { 304, "GL", "304", "Гренландия", "Greenland" },
                    { 308, "GD", "308", "Гренада", "Grenada" },
                    { 316, "GU", "316", "Гуам", "Guam" },
                    { 320, "GT", "320", "Гватемала", "Guatemala" },
                    { 324, "GN", "324", "Гвинея", "Guinea" },
                    { 328, "GY", "328", "Гаяна", "Guyana" },
                    { 332, "HT", "332", "Хаити", "Haiti" },
                    { 334, "HM", "334", "острови Хърд и Макдоналд", "Heard & McDonald Islands" },
                    { 336, "VA", "336", "Ватикан", "Vatican City" },
                    { 340, "HN", "340", "Хондурас", "Honduras" },
                    { 344, "HK", "344", "Хонконг, САР на Китай", "Hong Kong SAR" },
                    { 348, "HU", "348", "Унгария", "Hungary" },
                    { 352, "IS", "352", "Исландия", "Iceland" },
                    { 356, "IN", "356", "Индия", "India" },
                    { 360, "ID", "360", "Индонезия", "Indonesia" },
                    { 364, "IR", "364", "Иран", "Iran" },
                    { 368, "IQ", "368", "Ирак", "Iraq" },
                    { 372, "IE", "372", "Ирландия", "Ireland" },
                    { 376, "IL", "376", "Израел", "Israel" },
                    { 380, "IT", "380", "Италия", "Italy" },
                    { 384, "CI", "384", "Кот д’Ивоар", "Côte d’Ivoire" },
                    { 388, "JM", "388", "Ямайка", "Jamaica" },
                    { 392, "JP", "392", "Япония", "Japan" },
                    { 398, "KZ", "398", "Казахстан", "Kazakhstan" },
                    { 400, "JO", "400", "Йордания", "Jordan" },
                    { 404, "KE", "404", "Кения", "Kenya" },
                    { 408, "KP", "408", "Северна Корея", "North Korea" },
                    { 410, "KR", "410", "Южна Корея", "Korea" },
                    { 414, "KW", "414", "Кувейт", "Kuwait" },
                    { 417, "KG", "417", "Киргизстан", "Kyrgyzstan" },
                    { 418, "LA", "418", "Лаос", "Laos" },
                    { 422, "LB", "422", "Ливан", "Lebanon" },
                    { 426, "LS", "426", "Лесото", "Lesotho" },
                    { 428, "LV", "428", "Латвия", "Latvia" },
                    { 430, "LR", "430", "Либерия", "Liberia" },
                    { 434, "LY", "434", "Либия", "Libya" },
                    { 438, "LI", "438", "Лихтенщайн", "Liechtenstein" },
                    { 440, "LT", "440", "Литва", "Lithuania" },
                    { 442, "LU", "442", "Люксембург", "Luxembourg" },
                    { 446, "MO", "446", "Макао, САР на Китай", "Macao SAR" },
                    { 450, "MG", "450", "Мадагаскар", "Madagascar" },
                    { 454, "MW", "454", "Малави", "Malawi" },
                    { 458, "MY", "458", "Малайзия", "Malaysia" },
                    { 462, "MV", "462", "Малдиви", "Maldives" },
                    { 466, "ML", "466", "Мали", "Mali" },
                    { 470, "MT", "470", "Малта", "Malta" },
                    { 478, "MR", "478", "Мавритания", "Mauritania" },
                    { 480, "MU", "480", "Мавриций", "Mauritius" },
                    { 484, "MX", "484", "Мексико", "Mexico" },
                    { 492, "MC", "492", "Монако", "Monaco" },
                    { 496, "MN", "496", "Монголия", "Mongolia" },
                    { 498, "MD", "498", "Молдова", "Moldova" },
                    { 499, "ME", "499", "Черна гора", "Montenegro" },
                    { 500, "MS", "500", "Монтсерат", "Montserrat" },
                    { 504, "MA", "504", "Мароко", "Morocco" },
                    { 508, "MZ", "508", "Мозамбик", "Mozambique" },
                    { 512, "OM", "512", "Оман", "Oman" },
                    { 516, "NA", "516", "Намибия", "Namibia" },
                    { 520, "NR", "520", "Науру", "Nauru" },
                    { 524, "NP", "524", "Непал", "Nepal" },
                    { 528, "NL", "528", "Нидерландия", "Netherlands" },
                    { 531, "CW", "531", "Кюрасао", "Curaçao" },
                    { 533, "AW", "533", "Аруба", "Aruba" },
                    { 534, "SX", "534", "Синт Мартен", "Sint Maarten" },
                    { 540, "NC", "540", "Нова Каледония", "New Caledonia" },
                    { 548, "VU", "548", "Вануату", "Vanuatu" },
                    { 554, "NZ", "554", "Нова Зеландия", "New Zealand" },
                    { 558, "NI", "558", "Никарагуа", "Nicaragua" },
                    { 562, "NE", "562", "Нигер", "Niger" },
                    { 566, "NG", "566", "Нигерия", "Nigeria" },
                    { 570, "NU", "570", "Ниуе", "Niue" },
                    { 574, "NF", "574", "остров Норфолк", "Norfolk Island" },
                    { 578, "NO", "578", "Норвегия", "Norway" },
                    { 580, "MP", "580", "Северни Мариански острови", "Northern Mariana Islands" },
                    { 583, "FM", "583", "Микронезия", "Micronesia" },
                    { 584, "MH", "584", "Маршалови острови", "Marshall Islands" },
                    { 585, "PW", "585", "Палау", "Palau" },
                    { 586, "PK", "586", "Пакистан", "Pakistan" },
                    { 591, "PA", "591", "Панама", "Panama" },
                    { 598, "PG", "598", "Папуа-Нова Гвинея", "Papua New Guinea" },
                    { 600, "PY", "600", "Парагвай", "Paraguay" },
                    { 604, "PE", "604", "Перу", "Peru" },
                    { 608, "PH", "608", "Филипини", "Philippines" },
                    { 612, "PN", "612", "Острови Питкерн", "Pitcairn Islands" },
                    { 616, "PL", "616", "Полша", "Poland" },
                    { 620, "PT", "620", "Португалия", "Portugal" },
                    { 624, "GW", "624", "Гвинея-Бисау", "Guinea-Bissau" },
                    { 626, "TL", "626", "Тимор Лесте", "Timor-Leste" },
                    { 630, "PR", "630", "Пуерто Рико", "Puerto Rico" },
                    { 634, "QA", "634", "Катар", "Qatar" },
                    { 642, "RO", "642", "Румъния", "Romania" },
                    { 643, "RU", "643", "Русия", "Russia" },
                    { 646, "RW", "646", "Руанда", "Rwanda" },
                    { 652, "BL", "652", "Сен Бартелеми", "St. Barthélemy" },
                    { 654, "SH", "654", "Света Елена", "St Helena, Ascension, Tristan da Cunha" },
                    { 659, "KN", "659", "Сейнт Китс и Невис", "St. Kitts & Nevis" },
                    { 660, "AI", "660", "Ангуила", "Anguilla" },
                    { 662, "LC", "662", "Сейнт Лусия", "St. Lucia" },
                    { 663, "MF", "663", "Сен Мартен", "St. Martin" },
                    { 666, "PM", "666", "Сен Пиер и Микелон", "St. Pierre & Miquelon" },
                    { 670, "VC", "670", "Сейнт Винсънт и Гренадини", "St. Vincent & Grenadines" },
                    { 674, "SM", "674", "Сан Марино", "San Marino" },
                    { 678, "ST", "678", "Сао Томе и Принсипи", "São Tomé & Príncipe" },
                    { 682, "SA", "682", "Саудитска Арабия", "Saudi Arabia" },
                    { 686, "SN", "686", "Сенегал", "Senegal" },
                    { 688, "RS", "688", "Сърбия", "Serbia" },
                    { 690, "SC", "690", "Сейшели", "Seychelles" },
                    { 694, "SL", "694", "Сиера Леоне", "Sierra Leone" },
                    { 702, "SG", "702", "Сингапур", "Singapore" },
                    { 703, "SK", "703", "Словакия", "Slovakia" },
                    { 704, "VN", "704", "Виетнам", "Vietnam" },
                    { 705, "SI", "705", "Словения", "Slovenia" },
                    { 706, "SO", "706", "Сомалия", "Somalia" },
                    { 710, "ZA", "710", "Южна Африка", "South Africa" },
                    { 716, "ZW", "716", "Зимбабве", "Zimbabwe" },
                    { 724, "ES", "724", "Испания", "Spain" },
                    { 728, "SS", "728", "Южен Судан", "South Sudan" },
                    { 729, "SD", "729", "Судан", "Sudan" },
                    { 732, "EH", "732", "Западна Сахара", "Western Sahara" },
                    { 740, "SR", "740", "Суринам", "Suriname" },
                    { 748, "SZ", "748", "Есватини", "Eswatini" },
                    { 752, "SE", "752", "Швеция", "Sweden" },
                    { 756, "CH", "756", "Швейцария", "Switzerland" },
                    { 760, "SY", "760", "Сирия", "Syria" },
                    { 762, "TJ", "762", "Таджикистан", "Tajikistan" },
                    { 764, "TH", "764", "Тайланд", "Thailand" },
                    { 768, "TG", "768", "Того", "Togo" },
                    { 776, "TO", "776", "Тонга", "Tonga" },
                    { 780, "TT", "780", "Тринидад и Тобаго", "Trinidad & Tobago" },
                    { 784, "AE", "784", "Обединени арабски емирства", "United Arab Emirates" },
                    { 788, "TN", "788", "Тунис", "Tunisia" },
                    { 792, "TR", "792", "Турция", "Türkiye" },
                    { 795, "TM", "795", "Туркменистан", "Turkmenistan" },
                    { 796, "TC", "796", "острови Търкс и Кайкос", "Turks & Caicos Islands" },
                    { 800, "UG", "800", "Уганда", "Uganda" },
                    { 804, "UA", "804", "Украйна", "Ukraine" },
                    { 807, "MK", "807", "Северна Македония", "North Macedonia" },
                    { 818, "EG", "818", "Египет", "Egypt" },
                    { 826, "GB", "826", "Обединеното кралство", "United Kingdom" },
                    { 831, "GG", "831", "Гърнзи", "Guernsey" },
                    { 832, "JE", "832", "Джърси", "Jersey" },
                    { 833, "IM", "833", "остров Ман", "Isle of Man" },
                    { 834, "TZ", "834", "Танзания", "Tanzania" },
                    { 840, "US", "840", "Съединени щати", "United States" },
                    { 850, "VI", "850", "Американски Вирджински острови", "U.S. Virgin Islands" },
                    { 854, "BF", "854", "Буркина Фасо", "Burkina Faso" },
                    { 858, "UY", "858", "Уругвай", "Uruguay" },
                    { 860, "UZ", "860", "Узбекистан", "Uzbekistan" },
                    { 862, "VE", "862", "Венецуела", "Venezuela" },
                    { 876, "WF", "876", "Уолис и Футуна", "Wallis & Futuna" },
                    { 882, "WS", "882", "Самоа", "Samoa" },
                    { 887, "YE", "887", "Йемен", "Yemen" },
                    { 894, "ZM", "894", "Замбия", "Zambia" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnswerOptions_QuestionId",
                table: "AnswerOptions",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_Countries_IsoNumeric",
                table: "Countries",
                column: "IsoNumeric",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LessonCards_LessonId_Order",
                table: "LessonCards",
                columns: new[] { "LessonId", "Order" });

            migrationBuilder.CreateIndex(
                name: "IX_LessonCountry_LessonId",
                table: "LessonCountry",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_Slug",
                table: "Lessons",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Questions_LessonId",
                table: "Questions",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_QuizAttempts_LessonId",
                table: "QuizAttempts",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_QuizAttempts_UserId_LessonId",
                table: "QuizAttempts",
                columns: new[] { "UserId", "LessonId" });

            migrationBuilder.CreateIndex(
                name: "IX_UserLessonProgress_LessonId",
                table: "UserLessonProgress",
                column: "LessonId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnswerOptions");

            migrationBuilder.DropTable(
                name: "LessonCards");

            migrationBuilder.DropTable(
                name: "LessonCountry");

            migrationBuilder.DropTable(
                name: "QuizAttempts");

            migrationBuilder.DropTable(
                name: "UserLessonProgress");

            migrationBuilder.DropTable(
                name: "Questions");

            migrationBuilder.DropTable(
                name: "Countries");

            migrationBuilder.DropTable(
                name: "Lessons");
        }
    }
}
