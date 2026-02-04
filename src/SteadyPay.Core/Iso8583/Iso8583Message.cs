namespace SteadyPay.Core.Iso8583;

public sealed class Iso8583Message
{
    public Iso8583Message(string mti)
    {
        Mti = mti;
    }

    public string Mti { get; }

    public IDictionary<int, string> Fields { get; } = new SortedDictionary<int, string>();
}

