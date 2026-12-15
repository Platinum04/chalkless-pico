using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ChalkLess.Core.Assistant
{
    /// <summary>One measurement the assistant heard, before the tailor accepts it into the form.</summary>
    public sealed class SuggestedMeasurement
    {
        public SuggestedMeasurement(string name, int? valueCm, string note)
        {
            Name = name;
            ValueCm = valueCm;
            Note = note;
        }

        public string Name { get; }
        /// <summary>The whole-centimetre value to fill, or null when nothing is filled for this field.</summary>
        public int? ValueCm { get; }
        /// <summary>Why the value needs the tailor's attention, or null.</summary>
        public string Note { get; }
    }

    /// <summary>
    /// Builds the two proxy requests and checks the replies. Nothing here clamps, rounds or "fixes" a value:
    /// out-of-range numbers are kept and flagged, and anything that is not a whole centimetre is left unfilled.
    /// </summary>
    public static class AssistantMessages
    {
        public const int MaxTextLength = 1000;
        public const int MaxQuestionLength = 500;
        public const int MaxPlanLength = 8000;

        /// <summary>What each line style means. Mirrors the rendering rules; used to answer "what is this line?".</summary>
        public const string LineKey =
            "Solid line = cut. Dashed line = stitch. Dash-dot line = fold. Arrow = grainline. Short ticks = notches.";

        public static string MeasurementRequest(string garment, IReadOnlyList<string> names, IReadOnlyList<int> minimums,
            IReadOnlyList<int> maximums, string text)
        {
            if (names.Count != minimums.Count || names.Count != maximums.Count)
                throw new ArgumentException("Each measurement needs a minimum and a maximum.");
            var builder = new StringBuilder("{\"garment\":").Append(MiniJson.Quote(garment))
                .Append(",\"unit\":\"cm\",\"text\":").Append(MiniJson.Quote(Trim(text, MaxTextLength))).Append(",\"fields\":[");
            for (int index = 0; index < names.Count; index++)
            {
                if (index > 0) builder.Append(',');
                builder.Append("{\"name\":").Append(MiniJson.Quote(names[index]))
                    .Append(",\"min\":").Append(minimums[index].ToString(CultureInfo.InvariantCulture))
                    .Append(",\"max\":").Append(maximums[index].ToString(CultureInfo.InvariantCulture)).Append('}');
            }
            return builder.Append("]}").ToString();
        }

        /// <summary>
        /// Reads a <c>/measurements</c> reply into one suggestion per field, in the garment's order. Returns null when
        /// the reply is not usable.
        /// </summary>
        public static SuggestedMeasurement[] ParseMeasurementReply(string json, IReadOnlyList<string> names,
            IReadOnlyList<int> minimums, IReadOnlyList<int> maximums)
        {
            if (!MiniJson.TryParse(json, out object parsed) || !(parsed is Dictionary<string, object> reply) ||
                !reply.TryGetValue("values", out object valuesObject) || !(valuesObject is Dictionary<string, object> values))
                return null;
            if (reply.TryGetValue("unit", out object unit) && !(unit is string u && u == "cm")) return null;
            var unsure = new HashSet<string>(StringComparer.Ordinal);
            if (reply.TryGetValue("unsure", out object unsureObject) && unsureObject is List<object> unsureList)
                foreach (object name in unsureList)
                    if (name is string text) unsure.Add(text);

            var result = new SuggestedMeasurement[names.Count];
            for (int index = 0; index < names.Count; index++)
            {
                string name = names[index];
                values.TryGetValue(name, out object raw);
                if (!(raw is double number))
                {
                    result[index] = new SuggestedMeasurement(name, null, unsure.Contains(name) ? "Not sure. Please enter it." : "Not heard");
                    continue;
                }
                if (unsure.Contains(name))
                {
                    result[index] = new SuggestedMeasurement(name, null, $"Heard {Format(number)}, not sure. Please enter it.");
                    continue;
                }
                if (number != Math.Floor(number) || Math.Abs(number) > 100000)
                {
                    result[index] = new SuggestedMeasurement(name, null, $"Heard {Format(number)}. Enter whole cm yourself.");
                    continue;
                }
                int value = (int)number;
                string note = value < minimums[index] || value > maximums[index]
                    ? $"Outside {minimums[index]}–{maximums[index]} cm. Check it."
                    : null;
                result[index] = new SuggestedMeasurement(name, value, note);
            }
            return result;
        }

        public static string StepHelpRequest(string plan, string question) =>
            "{\"plan\":" + MiniJson.Quote(Trim(plan, MaxPlanLength)) + ",\"question\":" + MiniJson.Quote(Trim(question, MaxQuestionLength)) + "}";

        /// <summary>Reads a <c>/step-help</c> reply; null when there is no answer.</summary>
        public static string ParseStepHelpReply(string json)
        {
            if (!MiniJson.TryParse(json, out object parsed) || !(parsed is Dictionary<string, object> reply)) return null;
            return reply.TryGetValue("answer", out object answer) && answer is string text && text.Trim().Length > 0
                ? text.Trim()
                : null;
        }

        /// <summary>Reads the proxy's error message, if the body carries one.</summary>
        public static string ParseError(string json) =>
            MiniJson.TryParse(json, out object parsed) && parsed is Dictionary<string, object> reply &&
            reply.TryGetValue("error", out object error) && error is string text ? text : null;

        /// <summary>The cutting plan as plain text: the only facts step help may answer from.</summary>
        public static string PlanText(string garment, int stepNumber, int stepCount, string stepName, string instruction,
            string stepNote, string layNote, string pieces, IReadOnlyList<string> sewingOrder,
            IReadOnlyList<string> measurementNames, IReadOnlyList<string> measurementValues)
        {
            var builder = new StringBuilder();
            builder.Append("Garment: ").Append(garment).Append('\n');
            builder.Append("Current step: ").Append(stepNumber).Append(" of ").Append(stepCount).Append(", ").Append(stepName).Append('\n');
            Line(builder, "Instruction", instruction);
            Line(builder, "Step note", stepNote);
            Line(builder, "Lay note", layNote);
            Line(builder, "Pieces", pieces);
            if (sewingOrder != null && sewingOrder.Count > 0)
                builder.Append("Sewing order: ").Append(string.Join("; ", sewingOrder)).Append('\n');
            if (measurementNames != null && measurementValues != null && measurementNames.Count == measurementValues.Count)
            {
                builder.Append("Measurements (cm): ");
                for (int index = 0; index < measurementNames.Count; index++)
                    builder.Append(index > 0 ? ", " : string.Empty).Append(measurementNames[index]).Append(' ').Append(measurementValues[index]);
                builder.Append('\n');
            }
            builder.Append("Line key: ").Append(LineKey);
            return Trim(builder.ToString(), MaxPlanLength);
        }

        private static void Line(StringBuilder builder, string label, string text)
        {
            if (!string.IsNullOrWhiteSpace(text)) builder.Append(label).Append(": ").Append(text.Trim()).Append('\n');
        }

        private static string Trim(string text, int max)
        {
            text = (text ?? string.Empty).Trim();
            return text.Length <= max ? text : text.Substring(0, max);
        }

        private static string Format(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
