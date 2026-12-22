using System.Net;

namespace VR.MassPackagePurger.Tests.Leftovers
{
    /// <summary>
    /// The internet for tests: one answer for every request, or no connection at all.
    /// </summary>
    internal sealed class AnswerHandler : HttpMessageHandler
    {
        private readonly byte[]? answer;

        public AnswerHandler(byte[]? answer)
        {
            this.answer = answer;
        }

        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            this.RequestCount++;

            if (this.answer is null)
                throw new HttpRequestException("No connection");

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(this.answer) });
        }
    }
}
