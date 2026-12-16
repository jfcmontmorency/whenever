using System.Text;

namespace JFCartier.Whenever.Osc
{
    /// <summary>
    /// One OSC message: an address such as "/whenever/button" and zero or more values (int, float, string,
    /// bool). OSC is what TouchDesigner, Max, Pure Data, Ableton and Arduino libraries (CNMAT OSC) speak.
    /// </summary>
    public sealed class OscMessage
    {
        public readonly string Address;
        public readonly object[] Arguments;

        /// <summary>Counts the messages a listener received, starting at 1. 0 for a message that was never received.</summary>
        public long Serial { get; internal set; }

        public OscMessage(string address, params object[] arguments)
        {
            Address = address;
            Arguments = arguments ?? new object[0];
        }

        /// <summary>
        /// The first value as a number: an int or a float as it is, a bool as 1 or 0. A message with no value at
        /// all (a "bang", what a bare button sends) counts as 1. Text has no number.
        /// </summary>
        public bool TryGetNumber(out float value)
        {
            value = 0f;
            if (Arguments.Length == 0)
            {
                value = 1f;
                return true;
            }

            switch (Arguments[0])
            {
                case float f: value = f; return true;
                case int i: value = i; return true;
                case bool b: value = b ? 1f : 0f; return true;
                default: return false;
            }
        }

        public override string ToString()
        {
            var text = new StringBuilder(Address);
            foreach (object argument in Arguments)
            {
                text.Append(' ').Append(argument is bool b ? (b ? "true" : "false") : System.Convert.ToString(argument, System.Globalization.CultureInfo.InvariantCulture));
            }

            return text.ToString();
        }
    }
}
