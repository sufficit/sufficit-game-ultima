// Testes de integração do servidor Ultima (ASP.NET Core): sobem o build Release em um
// Uso: dotnet run --project tests/ServerIntegration -c Release -- [world] [assets] [garden] [diagnostics]
// O servidor precisa estar compilado: dotnet build app/UltimaServer.csproj -c Release
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using static Kit;

sealed class Failure(string message) : Exception(message);
