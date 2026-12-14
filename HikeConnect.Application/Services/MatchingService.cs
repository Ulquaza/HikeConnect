using System.Globalization;
using System.Text;
using HikeConnect.Core.Dtos;
using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;

namespace HikeConnect.Application.Services
{
    public class MatchingService : IMatchingService
    {
        private const string DefaultPacingKey = "pace_balanced";
        private const string DefaultConflictKey = "conflict_compromise";

        private static readonly string[] PacingPriority =
        {
            "pace_balanced",
            "pace_comfort",
            "pace_sport"
        };

        private static readonly string[] ConflictPriority =
        {
            "conflict_compromise",
            "conflict_direct",
            "conflict_avoid"
        };

        private static readonly Dictionary<string, string> PacingLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            ["pace_comfort"] = "Комфортный темп",
            ["pace_balanced"] = "Сбалансированный темп",
            ["pace_sport"] = "Спортивный темп"
        };

        private static readonly Dictionary<string, string> ConflictLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            ["conflict_compromise"] = "Компромиссный диалог",
            ["conflict_direct"] = "Прямой диалог",
            ["conflict_avoid"] = "Избегание конфликтов"
        };

        /// <summary>
        /// Темп похода — упорядоченная шкала, поэтому сравнивается дистанцией (Р2 F5), а не «равно/не равно».
        /// В профиле хранится подпись, ключи оставлены для устойчивости к старым данным.
        /// </summary>
        private static readonly Dictionary<string, int> PacingLevels = new(StringComparer.OrdinalIgnoreCase)
        {
            ["pace_comfort"] = 0,
            ["Комфортный темп"] = 0,
            ["pace_balanced"] = 1,
            ["Сбалансированный темп"] = 1,
            ["pace_sport"] = 2,
            ["Спортивный темп"] = 2
        };

        private const string PacingMetricLabel = "Темп в походе";
        private const string PacingMatchMessage = "Совпадает стиль темпа в походе.";
        private const string PacingWarningMessage = "Темп близкий, но не совпадает: возможны остановки и перестройка группы.";
        private const string PacingMismatchMessage = "Противоположные предпочтения по темпу движения.";
        private const string PacingCategoricalMismatch = "Разный предпочитаемый темп движения.";

        private static readonly Dictionary<string, SurveyContribution> ContributionByOption = new(StringComparer.OrdinalIgnoreCase)
        {
            // Темп
            ["pace_comfort"] = new("pace_comfort", null, 0, 5),
            ["pace_balanced"] = new("pace_balanced", null, 5, 10),
            ["pace_sport"] = new("pace_sport", null, 10, 15),

            // Стратегия в конфликте
            ["conflict_compromise"] = new(null, "conflict_compromise", 5, 10),
            ["conflict_direct"] = new(null, "conflict_direct", 10, 15),
            ["conflict_avoid"] = new(null, "conflict_avoid", 0, 5),

            // Риск
            ["risk_low"] = new(null, null, 10, 0),
            ["risk_medium"] = new(null, null, 20, 0),
            ["risk_high"] = new(null, null, 30, 0),

            // Дисциплина
            ["discipline_low"] = new(null, null, 0, 10),
            ["discipline_medium"] = new(null, null, 0, 20),
            ["discipline_high"] = new(null, null, 0, 30)
        };

        public BehavioralProfile BuildBehavioralProfile(BehavioralSurveySubmissionRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.UserId == Guid.Empty)
            {
                throw new ArgumentException("UserId is required.", nameof(request));
            }

            if (request.Answers is null || request.Answers.Count == 0)
            {
                throw new ArgumentException("At least one answer is required.", nameof(request));
            }

            var pacingScore = CreateCounter(PacingLabels.Keys);
            var conflictScore = CreateCounter(ConflictLabels.Keys);

            var riskTolerance = 0;
            var disciplineLevel = 0;

            foreach (var answer in request.Answers)
            {
                if (answer is null || string.IsNullOrWhiteSpace(answer.OptionCode))
                {
                    continue;
                }

                if (!ContributionByOption.TryGetValue(answer.OptionCode, out var contribution))
                {
                    throw new ArgumentException($"Unknown answer option: '{answer.OptionCode}'.", nameof(request));
                }

                if (!string.IsNullOrWhiteSpace(contribution.PacingKey))
                {
                    pacingScore[contribution.PacingKey] += 1;
                }

                if (!string.IsNullOrWhiteSpace(contribution.ConflictKey))
                {
                    conflictScore[contribution.ConflictKey] += 1;
                }

                riskTolerance += contribution.RiskDelta;
                disciplineLevel += contribution.DisciplineDelta;
            }

            var pacingKey = PickWinner(pacingScore, PacingPriority, DefaultPacingKey);
            var conflictKey = PickWinner(conflictScore, ConflictPriority, DefaultConflictKey);

            return new BehavioralProfile
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                PacingStyle = PacingLabels[pacingKey],
                ConflictStrategy = ConflictLabels[conflictKey],
                RiskTolerance = ClampToPercent(riskTolerance),
                DisciplineLevel = ClampToPercent(disciplineLevel),
                LastUpdatedAt = DateTime.UtcNow
            };
        }

        public CompatibilityReport BuildCompatibilityReport(BehavioralProfile authorProfile, BehavioralProfile targetProfile)
        {
            ArgumentNullException.ThrowIfNull(authorProfile);
            ArgumentNullException.ThrowIfNull(targetProfile);

            if (authorProfile.UserId == Guid.Empty)
            {
                throw new ArgumentException("Author profile must contain UserId.", nameof(authorProfile));
            }

            if (targetProfile.UserId == Guid.Empty)
            {
                throw new ArgumentException("Target profile must contain UserId.", nameof(targetProfile));
            }

            var riskPoints = new List<CompatibilityPoint>();
            var matchPoints = new List<CompatibilityPoint>();

            var paceScore = ScorePacing(
                authorProfile.PacingStyle,
                targetProfile.PacingStyle,
                maxWeight: 30,
                matchPoints,
                riskPoints);

            var conflictScore = ScoreCategorical(
                authorProfile.ConflictStrategy,
                targetProfile.ConflictStrategy,
                maxWeight: 25,
                matchCode: "conflict_match",
                matchMessage: "Похожие подходы к решению конфликтов.",
                mismatchCode: "conflict_mismatch",
                mismatchMessage: "Разные подходы к разрешению конфликтов.",
                metricLabel: "Конфликты в группе",
                matchPoints,
                riskPoints);

            var riskScore = ScoreNumeric(
                authorValue: authorProfile.RiskTolerance,
                targetValue: targetProfile.RiskTolerance,
                maxWeight: 25,
                metricCode: "risk_tolerance",
                metricLabel: "отношение к риску",
                matchPoints,
                riskPoints);

            var disciplineScore = ScoreNumeric(
                authorValue: authorProfile.DisciplineLevel,
                targetValue: targetProfile.DisciplineLevel,
                maxWeight: 20,
                metricCode: "discipline_level",
                metricLabel: "уровень дисциплины",
                matchPoints,
                riskPoints);

            var compatibilityPercentage = (int)Math.Round(
                paceScore + conflictScore + riskScore + disciplineScore,
                MidpointRounding.AwayFromZero);

            return new CompatibilityReport
            {
                Id = Guid.NewGuid(),
                AuthorId = authorProfile.UserId,
                TargetId = targetProfile.UserId,
                MatchPoints = matchPoints,
                RiskPoints = riskPoints,
                CompatibilityPercentage = ClampToPercent(compatibilityPercentage),
                SummaryText = GenerateSummaryText(compatibilityPercentage, matchPoints, riskPoints)
            };
        }

        private static Dictionary<string, int> CreateCounter(IEnumerable<string> keys)
        {
            return keys.ToDictionary(key => key, _ => 0, StringComparer.OrdinalIgnoreCase);
        }

        private static string PickWinner(IReadOnlyDictionary<string, int> score, IReadOnlyList<string> priority, string fallback)
        {
            if (score.Count == 0)
            {
                return fallback;
            }

            var maxValue = score.Values.Max();
            var winners = score
                .Where(x => x.Value == maxValue)
                .Select(x => x.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var option in priority)
            {
                if (winners.Contains(option))
                {
                    return option;
                }
            }

            return fallback;
        }

        private static int ClampToPercent(int value)
        {
            return Math.Clamp(value, 0, 100);
        }

        private static int ScoreCategorical(
            string? authorValue,
            string? targetValue,
            int maxWeight,
            string matchCode,
            string matchMessage,
            string mismatchCode,
            string mismatchMessage,
            string metricLabel,
            ICollection<CompatibilityPoint> matchPoints,
            ICollection<CompatibilityPoint> riskPoints)
        {
            if (!string.IsNullOrWhiteSpace(authorValue) &&
                !string.IsNullOrWhiteSpace(targetValue) &&
                string.Equals(authorValue, targetValue, StringComparison.OrdinalIgnoreCase))
            {
                matchPoints.Add(new CompatibilityPoint
                {
                    Code = matchCode,
                    Label = metricLabel,
                    Message = matchMessage,
                    Weight = maxWeight
                });

                return maxWeight;
            }

            riskPoints.Add(new CompatibilityPoint
            {
                Code = mismatchCode,
                Label = metricLabel,
                Message = mismatchMessage,
                Weight = maxWeight
            });

            return 0;
        }

        /// <summary>
        /// Темп сравнивается по дистанции на упорядоченной шкале комфортный → сбалансированный → спортивный.
        /// 0 шагов — совпадение, 1 шаг — риск с половинным весом, 2 шага — сильное расхождение.
        /// Неизвестные значения сравниваются как категории, чтобы не терять результат.
        /// </summary>
        private static double ScorePacing(
            string? authorValue,
            string? targetValue,
            int maxWeight,
            ICollection<CompatibilityPoint> matchPoints,
            ICollection<CompatibilityPoint> riskPoints)
        {
            if (!TryGetPacingLevel(authorValue, out var authorLevel) ||
                !TryGetPacingLevel(targetValue, out var targetLevel))
            {
                return ScoreCategorical(
                    authorValue,
                    targetValue,
                    maxWeight,
                    matchCode: "pace_match",
                    matchMessage: PacingMatchMessage,
                    mismatchCode: "pace_mismatch",
                    mismatchMessage: PacingCategoricalMismatch,
                    metricLabel: PacingMetricLabel,
                    matchPoints,
                    riskPoints);
            }

            var distance = Math.Abs(authorLevel - targetLevel);
            var score = maxWeight * (1d - distance / 2d);

            if (distance == 0)
            {
                matchPoints.Add(new CompatibilityPoint
                {
                    Code = "pace_match",
                    Label = PacingMetricLabel,
                    Message = PacingMatchMessage,
                    Weight = maxWeight
                });

                return score;
            }

            var isAdjacent = distance == 1;

            riskPoints.Add(new CompatibilityPoint
            {
                Code = isAdjacent ? "pace_warning" : "pace_mismatch",
                Label = PacingMetricLabel,
                Message = isAdjacent ? PacingWarningMessage : PacingMismatchMessage,
                Weight = isAdjacent ? maxWeight / 2 : maxWeight
            });

            return score;
        }

        private static bool TryGetPacingLevel(string? value, out int level)
        {
            level = 0;

            return !string.IsNullOrWhiteSpace(value)
                && PacingLevels.TryGetValue(value.Trim(), out level);
        }

        private static double ScoreNumeric(
            int authorValue,
            int targetValue,
            int maxWeight,
            string metricCode,
            string metricLabel,
            ICollection<CompatibilityPoint> matchPoints,
            ICollection<CompatibilityPoint> riskPoints)
        {
            var difference = Math.Abs(authorValue - targetValue);
            var normalizedDifference = Math.Min(difference, 100) / 100d;
            var score = maxWeight * (1d - normalizedDifference);

            var label = CapitalizeMetricLabel(metricLabel);

            if (difference <= 10)
            {
                matchPoints.Add(new CompatibilityPoint
                {
                    Code = $"{metricCode}_excellent",
                    Label = label,
                    Message = $"Очень близкое совпадение по параметру: {metricLabel}.",
                    Weight = 8
                });
            }
            else if (difference <= 25)
            {
                matchPoints.Add(new CompatibilityPoint
                {
                    Code = $"{metricCode}_good",
                    Label = label,
                    Message = $"Допустимое расхождение по параметру: {metricLabel}.",
                    Weight = 4
                });
            }
            else if (difference <= 40)
            {
                riskPoints.Add(new CompatibilityPoint
                {
                    Code = $"{metricCode}_warning",
                    Label = label,
                    Message = $"Замечено ощутимое расхождение по параметру: {metricLabel}.",
                    Weight = 6
                });
            }
            else
            {
                riskPoints.Add(new CompatibilityPoint
                {
                    Code = $"{metricCode}_critical",
                    Label = label,
                    Message = $"Критическое расхождение по параметру: {metricLabel}.",
                    Weight = 12
                });
            }

            return score;
        }

        private static string CapitalizeMetricLabel(string metricLabel)
        {
            if (string.IsNullOrWhiteSpace(metricLabel))
            {
                return metricLabel;
            }

            var culture = CultureInfo.GetCultureInfo("ru-RU");
            return char.ToUpper(metricLabel[0], culture) + metricLabel.Substring(1);
        }

        /// <summary>
        /// Сводный вывод по паре (Р2 F5: summary_text, Р1 4.4: «сгенерировать сводный вывод»).
        /// Собирается из топ-совпадений и топ-расхождений, чтобы текст всегда был непустым.
        /// </summary>
        private static string GenerateSummaryText(
            int compatibilityPercentage,
            IReadOnlyCollection<CompatibilityPoint> matchPoints,
            IReadOnlyCollection<CompatibilityPoint> riskPoints)
        {
            var percentage = ClampToPercent(compatibilityPercentage);
            var matched = DescribePoints(matchPoints);
            var risks = DescribePoints(riskPoints);

            var builder = new StringBuilder();
            builder.Append("Совместимость ").Append(percentage).Append("%.");

            if (matched.Count > 0)
            {
                builder.Append(" Совпадает: ").Append(string.Join(", ", matched)).Append('.');
            }

            if (risks.Count > 0)
            {
                builder.Append(" Расхождения: ").Append(string.Join(", ", risks)).Append('.');
            }
            else
            {
                builder.Append(" Существенных расхождений не выявлено.");
            }

            builder.Append(percentage switch
            {
                >= 75 => " Хорошая совместимость для совместного похода.",
                >= 50 => " Совместимость средняя: обсудите ключевые различия до выхода на маршрут.",
                _ => " Высокий риск конфликтов: подумайте о другом напарнике или снизьте требования."
            });

            return builder.ToString();
        }

        private static List<string> DescribePoints(IReadOnlyCollection<CompatibilityPoint> points)
        {
            return points
                .Where(point => point is not null)
                .OrderByDescending(point => point.Weight)
                .Select(point => string.IsNullOrWhiteSpace(point.Label)
                    ? HumanizePointCode(point.Code)
                    : point.Label!)
                .Select(LowercaseFirst)
                .Where(label => !string.IsNullOrWhiteSpace(label))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(3)
                .ToList();
        }

        private static string HumanizePointCode(string? code)
        {
            return string.IsNullOrWhiteSpace(code)
                ? string.Empty
                : code.Replace('_', ' ').Trim();
        }

        private static string LowercaseFirst(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            return char.ToLower(value[0], CultureInfo.GetCultureInfo("ru-RU")) + value[1..];
        }

        private sealed record SurveyContribution(
            string? PacingKey,
            string? ConflictKey,
            int RiskDelta,
            int DisciplineDelta);
    }
}
