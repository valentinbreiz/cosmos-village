using Transpose;

namespace Village;

/// <summary>
/// Transpose hangs each class on its namespace behind a getter, and V8 keeps
/// an object of hundreds of these as a dictionary: `Village.Sky.WeatherOf()`
/// then takes fifteen times as long as the same JavaScript. Here each getter
/// becomes the plain value it gives, and each such object the prototype of
/// another, which is what makes V8 lay it out as a fast one.
/// </summary>
public static class Speed
{
    /// <summary>
    /// To be called once, first thing: what ran before is already compiled for
    /// the slow ones. It sets the static fields of every class, which happens
    /// at their first use otherwise.
    /// </summary>
    public static void Settle()
    {
        Script.Write(@"
            const seen = new Set();
            const settle = (all) => {
                if (seen.has(all)) return;
                seen.add(all);
                for (const name of Object.getOwnPropertyNames(all)) {
                    const own = Object.getOwnPropertyDescriptor(all, name);
                    if (!own.get || !own.configurable) continue;
                    const value = all[name];
                    if (typeof value !== 'function') continue;
                    Object.defineProperty(all, name, { value, writable: true, enumerable: own.enumerable, configurable: true });
                }
                for (const name of Object.getOwnPropertyNames(all)) {
                    const own = Object.getOwnPropertyDescriptor(all, name);
                    if (typeof own.value === 'function' && own.value.$$name?.startsWith('Village.')) settle(own.value);
                }
                function Kept() { }
                Kept.prototype = all;
                const one = new Kept(), ask = () => typeof one.nothing;
                ask(); ask();
            };
            settle(globalThis.Village);
        ");
    }
}
