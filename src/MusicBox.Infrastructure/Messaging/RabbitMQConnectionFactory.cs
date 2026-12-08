using MusicBox.Application.Repositories;
using MusicBox.Domain.Enums;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace MusicBox.Infrastructure.Messaging
{

    public sealed class RabbitMQConnectionFactory
    {
        private readonly RabbitMQOptions _options;

        public RabbitMQConnectionFactory(RabbitMQOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public IConnection CreateConnection()
        {
            var factory = new ConnectionFactory
            {
                HostName = _options.Host,
                Port = _options.Port,
                UserName = _options.Username,
                Password = _options.Password,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
                DispatchConsumersAsync = true
            };

            return factory.CreateConnection();
        }
    }
}
