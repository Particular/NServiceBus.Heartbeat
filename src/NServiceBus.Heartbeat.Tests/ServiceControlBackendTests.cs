namespace ServiceControl.Plugin.Nsb6.Heartbeat.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using NServiceBus.Heartbeat;
    using NUnit.Framework;
    using Particular.Approvals;
    using Plugin.Heartbeat.Messages;

    [TestFixture]
    public class ServiceControlBackendTests
    {
        [Test]
        public void It_can_serialize_EndpointHeartbeat()
        {
            using var bufferWriter = new ArrayPoolBufferWriter<byte>();
            ServiceControlBackend.Serialize(new EndpointHeartbeat
            {
                EndpointName = "My.Endpoint",
                ExecutedAt = new DateTime(2016, 02, 01, 13, 59, 0, DateTimeKind.Utc),
                Host = "Host",
                HostId = Guid.Empty
            }, bufferWriter);
            Approver.Verify(Encoding.UTF8.GetString(bufferWriter.WrittenSpan));
        }

        [Test]
        public void It_can_serialize_RegisterEndpointStartup()
        {
            using var bufferWriter = new ArrayPoolBufferWriter<byte>();
            ServiceControlBackend.Serialize(new RegisterEndpointStartup
            {
                HostDisplayName = "Display name :-)",
                Endpoint = "My.Endpoint",
                HostProperties = new Dictionary<string, string>
                {
                    {"key1", "value1"},
                    {"key2", "value2"}
                },
                StartedAt = new DateTime(2016, 02, 01, 13, 59, 0, DateTimeKind.Utc),
                Host = "Host",
                HostId = Guid.Empty
            }, bufferWriter);
            Approver.Verify(Encoding.UTF8.GetString(bufferWriter.WrittenSpan));
        }
    }
}