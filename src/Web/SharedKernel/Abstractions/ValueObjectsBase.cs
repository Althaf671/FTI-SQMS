

namespace FTI.SQMS.Web.SharedKernel.Abstractions;

public abstract class ValueObjectBase : IEquatable<ValueObjectBase>
{
    public static bool operator ==(ValueObjectBase? a, ValueObjectBase? b)
    {
        if (a is null && b is null)
        {
            return true;
        }

        if (a is null || b is null)
        {
            return false;
        }

        var flag = a.Equals(b);

        return flag;
    }

    public static bool operator !=(ValueObjectBase? a, ValueObjectBase? b) =>
        !(a == b);


    public bool Equals(ValueObjectBase? other) =>
        other is not null && ValuesAreEqual(other);


    public override bool Equals(object? obj) =>
        obj is ValueObjectBase valueObjectBase && ValuesAreEqual(valueObjectBase);

    public abstract IEnumerable<object> GetAtomicValue();

    private bool ValuesAreEqual(ValueObjectBase valueObjectBase) =>
        GetAtomicValue()
            .SequenceEqual(valueObjectBase.GetAtomicValue());

    public override int GetHashCode() =>
        GetAtomicValue().Aggregate(
            default(int),
            (hashcode, value) =>
                HashCode.Combine(hashcode, value.GetHashCode())
        );
}