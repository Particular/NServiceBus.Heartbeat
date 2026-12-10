namespace NServiceBus.Heartbeat
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Performance.TimeToBeReceived;
    using Routing;
    using ServiceControl.Plugin.Heartbeat.Messages;
    using Transport;

    class ServiceControlBackend
    {
        public ServiceControlBackend(string destinationQueue, ReceiveAddresses? receiveAddresses)
        {
            this.destinationQueue = destinationQueue;
            this.receiveAddresses = receiveAddresses;
        }

        public Task Send(EndpointHeartbeat message, TimeSpan timeToBeReceived, IMessageDispatcher dispatcher, CancellationToken cancellationToken = default) =>
            Send(Serialize(message), message, timeToBeReceived, dispatcher, cancellationToken);

        public Task Send(RegisterEndpointStartup message, TimeSpan timeToBeReceived, IMessageDispatcher dispatcher, CancellationToken cancellationToken = default) =>
            Send(Serialize(message), message, timeToBeReceived, dispatcher, cancellationToken);

        internal static byte[] Serialize(EndpointHeartbeat message) => JsonSerializer.SerializeToUtf8Bytes(message, ServiceControlBackendJsonContext.Default.EndpointHeartbeat);

        internal static byte[] Serialize(RegisterEndpointStartup message) => JsonSerializer.SerializeToUtf8Bytes(message, ServiceControlBackendJsonContext.Default.RegisterEndpointStartup);

        Task Send(byte[] body, object message, TimeSpan timeToBeReceived, IMessageDispatcher dispatcher, CancellationToken cancellationToken)
        {
            var headers = new Dictionary<string, string>
            {
                [Headers.EnclosedMessageTypes] = message.GetType().FullName!,
                [Headers.ContentType] = ContentTypes.Json,
                [Headers.MessageIntent] = sendIntent
            };

            if (receiveAddresses != null)
            {
                headers[Headers.ReplyToAddress] = receiveAddresses.MainReceiveAddress;
            }

            var outgoingMessage = new OutgoingMessage(Guid.NewGuid().ToString(), headers, body);
            var properties = new DispatchProperties { DiscardIfNotReceivedBefore = new DiscardIfNotReceivedBefore(timeToBeReceived) };
            var operation = new TransportOperation(outgoingMessage, new UnicastAddressTag(destinationQueue), properties);
            return dispatcher.Dispatch(new TransportOperations(operation), new TransportTransaction(), cancellationToken);
        }

        readonly string sendIntent = MessageIntent.Send.ToString();
        readonly string destinationQueue;
        readonly ReceiveAddresses? receiveAddresses; // note that ReceiveAddresses will be null on send-only endpoints
    }

    [JsonSerializable(typeof(EndpointHeartbeat))]
    [JsonSerializable(typeof(RegisterEndpointStartup))]
    [JsonSerializable(typeof(string))]
    partial class ServiceControlBackendJsonContext : JsonSerializerContext;
}