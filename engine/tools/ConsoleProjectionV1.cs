// Console transport helper only. Mirrors the existing disclosed DTO projection;
// it never receives a simulation, grant, snapshot or command execution delegate.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Reflection;

namespace Decennium.ConsoleTransport
{
    public static class ProjectionV1
    {
        public static object Convert(object value, IDictionary payloads)
            => new Projector(payloads).Visit(value);

        private sealed class Projector
        {
            private readonly IDictionary payloads;
            private readonly Dictionary<Type, PropertyInfo[]> properties = new Dictionary<Type, PropertyInfo[]>();
            internal Projector(IDictionary payloads) { this.payloads = payloads; }
            private static object Get(object value, string field)
            {
                Type type = value.GetType();
                if (type.FullName == "Decennium.Foundation.Command" && field == "Consecrate")
                    return type.GetMethod("GetConsecrateRequest").Invoke(value, null);
                return type.GetProperty(field).GetValue(value);
            }
            internal object Visit(object value)
            {
                if (value == null) return null;
                Type type = value.GetType();
                if (type.IsEnum) return value.ToString();
                if (value is string || type.IsPrimitive || value is decimal) return value;
                if (value is IEnumerable sequence) {
                    var items = new List<object>();
                    foreach (object item in sequence) items.Add(Visit(item));
                    return items.ToArray();
                }
                var result = new OrderedDictionary(StringComparer.Ordinal);
                IEnumerable fields;
                if (type.FullName == "Decennium.Foundation.CharacterAdvancementRequest") {
                    string form;
                    if ((bool)Get(value, "UsesClericSettlementReceipt")) {
                        form = "ClericSettlement"; fields = new[] { "FeatureIds", "InvocationPath", "EarnedSpell" };
                    } else if ((bool)Get(value, "UsesLegacyPairReceipt")) {
                        form = "LegacyPair"; fields = new[] { "FeatureOne", "FeatureTwo" };
                    } else if ((int)Get(Get(value, "AsiAbilityIncreases"), "Count") != 0 || (string)Get(value, "FeatId") != "") {
                        form = "AsiFeat"; fields = new[] { "FeatureIds", "AsiAbilityIncreases", "FeatId" };
                    } else {
                        form = "Features"; fields = new[] { "FeatureIds" };
                    }
                    result.Add("ReceiptForm", form);
                } else if (type.Namespace == "Decennium.Foundation" && payloads.Contains(type.Name)) {
                    fields = (IEnumerable)payloads[type.Name];
                } else {
                    if (type.Namespace != "Decennium.Foundation.Laboratory" && type.Namespace != "Decennium.Foundation")
                        throw new InvalidOperationException("Unsupported output type.");
                    if (!properties.TryGetValue(type, out PropertyInfo[] found)) {
                        var selected = new List<PropertyInfo>();
                        foreach (PropertyInfo p in type.GetProperties())
                            if (p.CanRead && p.GetIndexParameters().Length == 0) selected.Add(p);
                        found = selected.ToArray(); properties.Add(type, found);
                    }
                    foreach (PropertyInfo p in found) result.Add(p.Name, Visit(p.GetValue(value)));
                    return result;
                }
                foreach (object field in fields) {
                    string name = (string)field;
                    result.Add(name, Visit(Get(value, name)));
                }
                return result;
            }
        }
    }
}
