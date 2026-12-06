using System;
using System.Collections.Generic;
using System.Text;

namespace MusicBox.Infrastructure.Messaging
{

    public sealed record RabbitMQOptions
    {
        public string Host { get; init; } = "localhost";
        public int Port { get; init; } = 5672;
        public string Username { get; init; } = "guest";
        public string Password { get; init; } = "guest";
    }
}
