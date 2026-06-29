using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq; // You'll need this for JObject

public class BuildingCapabilityConverter : JsonConverter<IBuildingCapability>
{
    public override IBuildingCapability ReadJson(JsonReader reader, Type objectType, IBuildingCapability existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        // Load the entire JSON object for the current capability
        JObject jsonObject = JObject.Load(reader);
        // Try to get the 'type' property (case-insensitive)
        if (!jsonObject.TryGetValue("type", StringComparison.OrdinalIgnoreCase, out JToken typeToken))
        {
            throw new JsonSerializationException("Building capability JSON missing 'type' property.");
        }

        BuildingCapabilityType capabilityType;
        try
        {
            // Parse the string 'type' from JSON into your enum
            capabilityType = (BuildingCapabilityType)Enum.Parse(typeof(BuildingCapabilityType), typeToken.ToString(), true);
        }
        catch (ArgumentException)
        {
            throw new JsonSerializationException($"Invalid BuildingCapabilityType value: {typeToken.ToString()}");
        }

        IBuildingCapability capability = null;

        // Instantiate the correct concrete class based on the parsed type
        switch (capabilityType)
        {
            case BuildingCapabilityType.Shelter:
                // Create a new instance
                HousingCapability housing = new HousingCapability();
                
                // Use Value<T>() to safely get the values from the JObject and assign them
                housing.housingCapacity = jsonObject.Value<int>("housingCapacity");
                housing.baseDeathReduction = jsonObject.Value<float>("baseDeathReduction");
                
                capability = housing;
                break;
            
            case BuildingCapabilityType.Production:
                ProductionCapability production = new ProductionCapability();
                
                production.outputResource = jsonObject.Value<ResourceType>("outputResource");
                production.productionRatePerWorker = jsonObject.Value<float>("productionRatePerWorker");
                production.maxWorkers = jsonObject.Value<int>("maxWorkers");
                
                capability = production;
                break;
            
            // Add other cases here
            default:
                throw new JsonSerializationException($"Unknown or unhandled BuildingCapabilityType: {capabilityType}");
        }

        // Populate the properties of the newly created concrete object
        // from the rest of the JSON data using the default serializer
        return capability;
    }

    public override void WriteJson(JsonWriter writer, IBuildingCapability value, JsonSerializer serializer)
    {
        // This method is for serializing your capabilities back to JSON.
        // If you only deserialize, you can leave this minimal.
        // Otherwise, you would serialize the concrete object and ensure the 'type' field is written.
        // A common pattern is to serialize the concrete object and then manipulate the JObject.

        JObject jo = JObject.FromObject(value, serializer);

        // Ensure the 'type' property is at the beginning (optional, for readability)
        jo.Remove("Type"); // Remove the C# 'Type' property to avoid duplication if it's already serialized
        JProperty typeProp = new JProperty("type", value.type.ToString());
        jo.AddFirst(typeProp); // Add the 'type' property from your enum value

        jo.WriteTo(writer);
    }
}