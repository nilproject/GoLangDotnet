namespace GoLangDotnet.Expressions;

public enum Operation : byte
{
    None = 0,
    Mul,
    Div,
    Mod,
    ShiftLeft,
    ShiftRight,
    And,
    AndNot,

    Add,
    Subtract,
    Or,
    Xor,

    Equal,
    NotEqual,
    Less,
    LessOrEqual,
    Greater,
    GreaterOrEqual,

    LogicalAnd,

    LogicalOr,
}
