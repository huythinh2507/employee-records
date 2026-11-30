using System.Text.Json.Serialization;

namespace EmployeeRecords.Core.Models;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
[JsonSerializable(typeof(List<EmployeeRecord>))]
public sealed partial class EmployeeJsonContext : JsonSerializerContext;
