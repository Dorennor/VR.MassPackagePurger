using System.Reflection;

namespace VR.MassPackagePurger.Tests.Leftovers
{
    /// <summary>
    /// Stands in for any interface: answers with the given values by method name, and with nothing otherwise.
    /// </summary>
    public class InterfaceStub : DispatchProxy
    {
        private IReadOnlyDictionary<string, object?> answers = new Dictionary<string, object?>();

        public List<string> Calls { get; } = [];

        public static T Create<T>(params (string Method, object? Answer)[] answers)
            where T : class
        {
            var stub = Create<T, InterfaceStub>();
            ((InterfaceStub)(object)stub).answers = answers.ToDictionary(answer => answer.Method, answer => answer.Answer);

            return stub;
        }

        public static IReadOnlyList<string> GetCalls(object stub)
        {
            return ((InterfaceStub)stub).Calls;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            this.Calls.Add(targetMethod!.Name);

            return this.answers.GetValueOrDefault(targetMethod.Name);
        }
    }
}
