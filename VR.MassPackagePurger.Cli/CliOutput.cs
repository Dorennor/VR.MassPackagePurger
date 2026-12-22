using System.Text;

namespace VR.MassPackagePurger.Cli
{
    /// <summary>
    /// BCU-console output: with /F the serialized data owns standard output and every message goes to standard error.
    /// </summary>
    public sealed class CliOutput
    {
        private readonly TextWriter messages;
        private readonly Lazy<StreamReader> pipedAnswers = new(() => CreateReader(Console.OpenStandardInput(), Console.InputEncoding));

        public CliOutput(bool dataOnStandardOutput, bool verbose)
        {
            this.Verbose = verbose;
            this.messages = Console.Out;

            if (dataOnStandardOutput)
                this.messages = Console.Error;
        }

        public bool Verbose { get; }

        public void Line(string text)
        {
            this.messages.WriteLine(text);
        }

        public void Detail(string text)
        {
            if (this.Verbose)
                this.messages.WriteLine(text);
        }

        public static void Data(string text)
        {
            Console.Out.WriteLine(text);
        }

        /// <summary>
        /// [Y]es/[N]o; anything but Y is no. Without a console to read from, the answer is no.
        /// </summary>
        public bool Confirm(string question)
        {
            this.messages.WriteLine(question + " [Y]es/[N]o");

            if (Console.IsInputRedirected)
                return IsYes(this.pipedAnswers.Value.ReadLine());

            return Console.ReadKey(true).Key == ConsoleKey.Y;
        }

        /// <summary>
        /// Unlike <see cref="Console.In"/> this skips the byte order mark PowerShell can send before the first answer.
        /// </summary>
        internal static StreamReader CreateReader(Stream input, Encoding encoding)
        {
            return new StreamReader(input, encoding, true);
        }

        internal static bool IsYes(string? answer)
        {
            return string.Equals(answer?.Trim(), "y", StringComparison.OrdinalIgnoreCase);
        }
    }
}