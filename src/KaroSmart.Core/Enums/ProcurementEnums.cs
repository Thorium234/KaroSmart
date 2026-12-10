namespace KaroSmart.Core.Enums;

public enum ProcurementCategory
{
    Supplies,
    Equipment,
    Services,
    Construction,
    Consulting,
    Other
}

public enum ProcurementRequestStatus
{
    Draft,
    Submitted,
    Approved,
    Rejected,
    Converted
}

public enum TenderType { Open, Restricted, DirectQuote }

public enum TenderStatus
{
    Draft,
    Published,
    Closed,
    Evaluated,
    Awarded,
    Cancelled
}

public enum BidStatus { Pending, Evaluated, Successful, Unsuccessful, Withdrawn }

public enum ContractStatus { Draft, Active, Completed, Terminated, Cancelled }

public enum StatementDirection { Debit, Credit }

public enum MatchStatus { Unmatched, Matched, Ignored }

public enum ReconciliationStatus { Draft, Locked, Blocked }

public enum CalendarCategory { Term, Holiday, Exam, Event, Deadline }
