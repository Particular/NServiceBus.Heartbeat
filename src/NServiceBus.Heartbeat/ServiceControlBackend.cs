namespace NServiceBus.Heartbeat
{
    using System;
    using System.Buffers;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Text.Json.Serialization.Metadata;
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
            Send(message, ServiceControlBackendJsonContext.Default.EndpointHeartbeat, timeToBeReceived, dispatcher, cancellationToken);

        public Task Send(RegisterEndpointStartup message, TimeSpan timeToBeReceived, IMessageDispatcher dispatcher, CancellationToken cancellationToken = default) =>
            Send(message, ServiceControlBackendJsonContext.Default.RegisterEndpointStartup, timeToBeReceived, dispatcher, cancellationToken);

        internal static void Serialize(EndpointHeartbeat message, IBufferWriter<byte> destination) =>
            Serialize(message, ServiceControlBackendJsonContext.Default.EndpointHeartbeat, destination);

        internal static void Serialize(RegisterEndpointStartup message, IBufferWriter<byte> destination) =>
            Serialize(message, ServiceControlBackendJsonContext.Default.RegisterEndpointStartup, destination);

        static void Serialize<TMessage>(TMessage message, JsonTypeInfo<TMessage> typeInfo, IBufferWriter<byte> destination)
        {
            using var writer = new Utf8JsonWriter(destination);
            JsonSerializer.Serialize(writer, message, typeInfo);
        }

        async Task Send<TMessage>(TMessage message, JsonTypeInfo<TMessage> typeInfo, TimeSpan timeToBeReceived, IMessageDispatcher dispatcher, CancellationToken cancellationToken)
        {
            using var bufferWriter = new ArrayPoolBufferWriter<byte>();
            Serialize(message, typeInfo, bufferWriter);
            await Send(bufferWriter.WrittenMemory, typeof(TMessage).FullName!, timeToBeReceived, dispatcher, cancellationToken).ConfigureAwait(false);
        }

        Task Send(ReadOnlyMemory<byte> body, string messageType, TimeSpan timeToBeReceived, IMessageDispatcher dispatcher, CancellationToken cancellationToken)
        {
            var headers = new Dictionary<string, string>
            {
                [Headers.EnclosedMessageTypes] = messageType,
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
    sealed partial class ServiceControlBackendJsonContext : JsonSerializerContext;
}