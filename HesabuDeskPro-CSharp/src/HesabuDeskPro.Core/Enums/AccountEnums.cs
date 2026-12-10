namespace HesabuDeskPro.Core.Enums;

public enum AccountType
{
    CashAtBank,
    BankTuition,
    BankBoarding,
    BankInfrastructure,
    AccountsReceivable,
    TuitionIncome,
    BoardingIncome,
    ActivityFees,
    FeesBoardingActivity,
    GovtCapitationTuition,
    InfrastructureGrant,
    TeachingLearningMaterials,
    InfrastructureExpansion,
    SalariesExpense,
    PayePayable,
    NssfPayable,
    ShifPayable,
    AhlPayable,
    Creditors,
    Capital,
    Equity
}

public enum TransactionType
{
    FeeCharge,
    FeeReceipt,
    PaymentVoucher,
    PayrollPost,
    PayrollReversal,
    JournalAdjustment,
    BankCharge
}

public enum NormalBalance { Debit, Credit }

public enum PaymentMode { Cash, Bank, Mpesa, Cheque, MobileMoney }

public enum VoucherStatus { Draft, PendingApproval, Approved, Posted, Rejected, Reversed }

public enum ApprovalAction { Approve, Reject }

public enum StudentStatus { Active, Inactive, Transferred, Withdrawn, Graduated }

public enum AcademicTerm { Term1, Term2, Term3 }

public enum TermStatus { Planned, Active, Ended }

public enum BoardingStatus { Day, Boarder }
