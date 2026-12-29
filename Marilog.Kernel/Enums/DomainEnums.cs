namespace Marilog.Kernel.Enums
{
    //---inbox

    public enum InboxDirection
    {
        In = 1,
        Out = 2
    }

    //---back up
    public enum BackupJobStatus
    {
        Running = 0,
        Ready = 1,
        Failed = 2
    }

    //Voyage after Refactor Enums
    /// <summary>Fixed on purpose — code behaviour (UI fields, cargo extensions) depends on it.</summary>
    public enum CargoCategory
    {
        DryBulk = 1,
        LiquidBulk = 2,
        GeneralCargo = 3,
        Livestock = 4,
        RoRo = 5,
        Container = 6
    }

    /// <summary>Fixed on purpose — reports must know the unit to total correctly.</summary>
    public enum CargoUnit
    {
        MT = 1,
        CBM = 2,
        Units = 3,
        Heads = 4,
        TEU = 5
    }

    public enum CargoOperation
    {
        Load = 1,
        Discharge = 2
    }
    public enum InboxSource
    {
        Email = 1,
        WhatsApp = 2,
        Phone = 3,
        Paper = 4,
        Other = 5
    }

    //====Currences=====================================
    public enum RateTrend
    {
         Unknown = 0,
         Up = 1,
         Down = 2,
         Flat = 3
    }

    //===Swift===========================================

    public enum SwiftFeeStage
    {
        SenderBank = 1,
        IntermediaryBank = 2,
        ReceiverBank = 3
    }


    
    public enum SwiftChargeBearer
    {
        None = 0,
        Our = 1,
        Sha = 2,
        Ben = 3
    }

    //===Permissions=====================================
    public enum RoleManagementResult
    {
        Success,
        NotFound,
        NameTaken,
        InvalidName,
        RoleInUse,
        InvalidRole,
        Failed
    }

    public enum AppScreen
    {
        FinancialDashboard = 1,
        OperationalDashboard = 2,
        DataBackup = 3,
        DataRestore = 4,
        OwnerDashboard = 5,
        CompanyResults = 6
    }

    // Lines of "Needs attention" on the owner page, in the order they are shown.
    public enum OwnerAttentionKind
    {
        PayablesOverdue = 1,
        ReceivablesOverdue = 2,
        VesselsWithExpiredCertificates = 3,
        UnallocatedMoney = 4,
        CertificatesExpiring = 5,
        ExpiredCrewContracts = 6
    }
    public enum PermissionTargetKind
    {
        Entity = 1,
        Screen = 2
    }
    [Flags]
    public enum PermissionAction
    {
        None = 0,
        Read = 1,
        Create = 2,
        Update = 4,
        Delete = 8
    }
    public enum UserManagementResult
    {
        Success,
        NotFound,
        UserNameTaken,
        InvalidPassword,
        LastSuperAdmin,
        CannotModifySelf,
        Failed
    }
    public enum AuditOperation
    {
        Create = 1,
        Update = 2,
        Delete = 3,
        Purge = 4
    }
    public enum LoginResult
    {
        Success,
        InvalidCredentials,
        LockedOut
    }
    public enum UpstreamTileStatus { Ok, NotFound, Failed }
    public enum CertificateExpiryStatus
    {
        Valid = 1,
        ExpiringSoon = 2,
        Expired = 3,
        NoExpiry = 4
    }
    public enum PersonCertificateType
    {
        Other = 0,

        // ===== STCW Certificates =====
        StcwBasicSafetyTraining,            // BST
        StcwAdvancedFireFighting,
        StcwMedicalFirstAid,
        StcwMedicalCare,
        StcwProficiencyInSurvivalCraft,     // PSCRB
        StcwSecurityAwareness,
        StcwDesignatedSecurityDuties,
        StcwCertificateOfCompetency,        // COC - حسب الرتبة (Officer/Master/Engineer)
        StcwCertificateOfProficiency,       // COP
        StcwWatchkeeping,
        StcwCrowdManagement,                // للسفن الراكبين
        StcwTankerFamiliarization,          // Oil/Chemical/Gas tanker endorsement

        // ===== Medical =====
        MedicalFitnessCertificate,          // ENG1 أو ما يعادلها
        YellowFeverVaccinationCertificate,
        Covid19VaccinationCertificate,

        // ===== Identity & Travel Documents =====
        Passport,
        SeamanBook,                         // Seafarer's Identity Document (SID)
        Visa,
        NationalId,
        UsSeamanVisa,                       // C1/D Visa - شائع لبعض الموانئ

        // ===== Employment / Labour =====
        SeafarerEmploymentAgreement,        // SEA - MLC 2006
        DischargeBook,
        AntiBullyingHarassmentTraining,

        // ===== Endorsements / Flag-specific =====
        GmdssOperatorCertificate,
        FlagStateEndorsement,               // Endorsement attesting COC recognition

        // ===== Other Training =====
        SecurityTrainingCertificate,        // ISPS-related for individuals
        DrugAndAlcoholTestCertificate
    }

    public enum VesselCertificateType
    {
        Other = 0,

        // ===== Statutory Certificates (SOLAS / MARPOL / Load Line) =====
        SafetyManagementCertificate,        // SMC - ISM Code
        DocumentOfCompliance,               // DOC - ISM Code (company-level, لكن بيتربط بالباخرة)
        InternationalShipSecurityCertificate, // ISSC - ISPS Code
        InternationalLoadLineCertificate,   // ILLC
        InternationalTonnageCertificate,    // ITC 1969
        SafetyConstructionCertificate,      // SOLAS Ch. II-1/II-2
        SafetyEquipmentCertificate,         // SOLAS Ch. III
        SafetyRadioCertificate,             // SOLAS Ch. IV
        CargoShipSafetyCertificate,         // مجمع (لو مطبق بدل الثلاثة فوق)
        PassengerShipSafetyCertificate,

        // MARPOL Annexes
        InternationalOilPollutionPreventionCertificate, // IOPP - Annex I
        InternationalSewagePollutionPreventionCertificate, // ISPP - Annex IV
        InternationalAirPollutionPreventionCertificate, // IAPP - Annex VI
        InternationalEnergyEfficiencyCertificate,       // IEEC - Annex VI
        BallastWaterManagementCertificate,              // BWM Convention

        // Labour / Crew
        MaritimeLabourCertificate,          // MLC 2006
        DeclarationOfMaritimeLabourCompliance, // DMLC

        // ===== Class Certificates =====
        ClassCertificate,                   // Certificate of Class
        HullClassCertificate,
        MachineryClassCertificate,
        ContinuousSurveyReport,

        // ===== Flag State =====
        CertificateOfRegistry,              // شهادة التسجيل
        FlagStateAuthorizationCertificate,

        // ===== Port State Control / Inspection =====
        PortStateControlInspectionReport,

        // ===== Insurance / Financial =====
        CivilLiabilityCertificate,          // CLC - Oil Pollution
        BunkerConventionCertificate,        // Bunker Oil Pollution
        P_and_I_CertificateOfEntry,         // P&I Club

        // ===== Radio / Communication =====
        ShipStationLicence,

        // ===== Other Operational =====
        MinimumSafeManningDocument,
        GarbageManagementPlanCertificate,
        OilRecordBookCertificate,
        WreckRemovalConventionCertificate,   // 32 - Nairobi WRC 2007
        MlcFinancialSecurityCertificate,     // 33 - MLC Reg 2.5 / 4.2
        FdAndDCertificateOfCover             // 34 - FD&D
    }
    public enum PhoneType { Office, Mobile, Fax, WhatsApp }
    public enum EmailRole { General, Operations, Accounts, Legal, Technical }

    // What a Company record stands for: shareholders and owners are Company records too.
    public enum PartyKind
    {
        Company = 1,
        Individual = 2,
        Government = 3,
        Organization = 4,
        Association = 5
    }

    // How a vessel's management fee is worked out.
    public enum FeeBasis
    {
        PerDay = 1,
        PerMonth = 2,
        PerYear = 3,
        PercentOfRevenue = 4,
        PercentOfCosts = 5
    }

    // Decides who carries a loss: the company itself, or its shareholders.
    public enum LegalForm
    {
        Unknown = 0,
        LimitedLiability = 1,
        Partnership = 2
    }

    public enum BlType
    {
        Straight,      // Non-negotiable, named consignee
        OrderBl,       // Negotiable, transferable by endorsement
        BearerBl       // Negotiable, no named consignee
    }
    public enum ContractRole
    {
        Owner,      // المالك
        Charterer,  // المستأجر
        Agent,      // الوكيل
        Supplier,   // المورد
        Guarantor,  // الضامن
    }

    public enum CrewSuitabilityRating
    {
        None = 0,
        Good = 1,
        Average = 2,
        Poor = 3,
        Dangerous = 4
    }
    public enum CrewContractStatus
    {
        Valied,
        Expiring,
        Expired
    }

    public enum BlIssuanceType
    {
        Master,        // MBL - issued by the actual carrier/vessel owner
        House          // HBL - issued by freight forwarder / NVOCC / agent
    }

    public enum FreightTerms
    {
        Prepaid,            // Shipper pays freight
        Collect,            // Consignee pays at destination
        ThirdParty,         // Third party pays
        AsPerCharterParty   // Freight payable as per C/P (Congenbill)
    }
    public enum EntityType
    {
        
        CrewContract = 1,
        CrewPayroll = 2,
        Document = 3,
        EmailAttachment = 4,
        SwiftTransfer = 5,
        Person = 6,
        Vessel = 7,
        AContract = 8,
        Bank = 9,
        Company = 10,
        PersonCertificate = 11,
        VesselCertificate = 12,
        Email = 13,
        Voyage = 14,
        AiProvider = 15,
        AppTheme = 16,
        NavItem = 17,
        CharterTerms = 18,
        LaytimeCalculation = 19,
        LaytimeException = 20,
        LaytimeSegment = 21,
        SofEvent = 22,
        BillOfLading = 23,
        Country = 24,
        CrewPayrollDisbursement = 25,
        Currency = 26,
        DocumentAdjustment = 27,
        DocumentType = 28,
        Office = 29,
        Payment = 30,
        Port = 31,
        Rank = 32,
        StoredFile = 33,
        StoredFolder = 34,
        Tag = 35,
        User = 36,
        AuditLog = 37,
        Role = 38,
        RolePermission = 39,
        UserRole = 40,
        SwiftBankFee = 41,
        InboxEntry = 42,
        InboxEntryLink = 43,
        ContractType = 44,
        ContractRole = 45,
        CargoType = 46,
        VesselType = 47,
        Comment = 48,
        VoyageStop = 49,
        DocumentItem = 50,
        VoyageCargo = 51,
        VoyageContract = 52,
        DocumentTemplate = 53,
        DocumentGroup = 54,
        Reminder = 55,
        Shareholding = 56,
        ManagementAgreement = 57,
        Distribution = 58,
        DistributionLine = 59,
        NONE = 0
    }
    
    public enum AiProviderType
    {
        OpenAI = 1,
        Anthropic = 2,
        AzureOpenAI = 3,
        GoogleGemini = 4,
        Ollama = 5
    }

    public enum AiProviderPurpose
    {
        Chat = 1,
        Embedding = 2
    }
    public enum OperationType
    {
        Loading = 1,
        Discharging = 2
    }

    public enum LaytimeStatus
    {
        Draft = 1,
        Computed = 2,
        Finalized = 3
    }

    public enum LaytimeImpactType
    {
        FullCount = 1,
        NoCount = 2,
        ProRata = 3
    }

    /// <summary>
    /// نوع التقويم المستخدم في احتساب الـ Laytime — مصطلحات Charter Party الرسمية.
    /// SHINC  = Sundays and Holidays Included
    /// SHEX   = Sundays and Holidays Excluded
    /// SSHINC = Saturdays, Sundays and Holidays Included
    /// </summary>
    public enum LaytimeCalendarType
    {
        SHINC = 1,
        SHEX = 2,
        SSHINC = 3,
        WeatherWorkingDay = 4
    }

    public enum DespatchBasis
    {
        OnWorkingTimeSaved = 1,
        OnAllTimeSaved = 2
    }

    public enum LaytimeExceptionType
    {
        Rain = 1,
        CraneBreakdown = 2,
        SurveyDelay = 3,
        Holiday = 4,
        MechanicalFailure = 5,
        Strike = 6,
        PortCongestion = 7,
        Custom = 8,
        Other = 9,
        UnlessUsed = 10
    }

    /// <summary>
    /// أنواع أحداث Statement of Facts.
    /// الترتيب العددي لا يعكس تسلسلاً إجبارياً — الترتيب يحدده EventTime.
    /// </summary>
    public enum SofEventType
    {
        NorTendered = 1,
        NorAccepted = 2,
        LaytimeCommenced = 3,   // بدء احتساب الـ Laytime الفعلي
        PilotOnBoard = 4,
        VesselBerthed = 5,
        GangwayDown = 6,
        HatchesOpen = 7,
        LoadingCommenced = 8,
        LoadingCompleted = 9,
        DischargingCommenced = 10,
        DischargingCompleted = 11,
        LaytimeCompleted = 12,  // نهاية احتساب الـ Laytime
        DraftSurveyStart = 13,
        DraftSurveyEnd = 14,
        CraneBreakdownStart = 15,
        CraneBreakdownEnd = 16,
        RainStart = 17,
        RainEnd = 18,
        ShiftingStart = 19,
        ShiftingEnd = 20,
        HatchesClosed = 21,
        VesselUnberthed = 22,
        NorRejected = 23,
        Custom = 99
    }

    //Email Enums
    public enum EmailDirection { Outbound, Inbound }
    public enum EmailStatus { Draft, Sent, Received, Failed }
    public enum ParticipantRole { From, To, Cc }
    public enum ParticipantType { Company, Vessel }

    public enum EmailProviderType
    {
        Imap = 0,
        MicrosoftGraph = 1,
        Gmail = 2
    }


    //Payroll Enums
    public enum PayrollStatus { Draft, Approved, PartiallyPaid, FullyPaid, Cancelled }
    public enum PaymentMethod
    {
        CashOnBoard,   // نقداً على ظهر الباخرة 
        CashAtOffice,  // نقداً في مكتب الشركة 
        BankTransfer,
        Swift,
        Cash,
        Cheque,
        CreditBalance,
        CreditCard,
        Other,
        CigarettesOnBoard,  // هدايا دخان من مخزون الباخرة (بسعر الكلفة)
        Offset              // مقاصة بين مستندين لنفس الشركتين بعكس بعض — بلا حركة مصاري
    }
    public enum DisbursementStatus { Pending, Confirmed, Cancelled }
    public enum WagesPaidBy
    {
        Office = 0,   // الراتب محسوب ومدفوع من المكتب
        Master = 1    // الراتب على حساب الكابتن (Master's General Account)
    }

    //Rank Enums
    public enum Department { DECK, ENGINE, CATERING }

    //Voyage Enums
    public enum VoyageStatus { PLANNED, UNDERWAY, COMPLETED, CANCELLED }
    public enum FinancialSide
    {
        None = 0,
        Revenue = 1,
        Expense = 2,
        AssetPurchase = 3,   // شراء أصل: المصاري طالعة (شراء باخرة، عربون، عمولة شراء)
        AssetSale = 4,       // بيع أصل: المصاري داخلة (بيع باخرة أو حصة منها)
        DistributionPayable = 5,     // الشركة عليها لمساهمها: حصته من الربح (من التوزيع فقط)
        DistributionReceivable = 6   // المساهم عليه للشركة: حصته من خسارة أو طلب تمويل (من التوزيع فقط)
    }

    public enum DistributionKind
    {
        Profit = 1,
        LossAllocation = 2,
        CashCall = 3
    }

    public enum DistributionStatus
    {
        Draft = 1,
        Approved = 2,
        Cancelled = 3
    }


    public enum DocumentPaymentStatus
    {
        Unpaid = 0,
        PartiallyPaid = 1,
        Paid = 2
    }

    // Due filter: only documents that still have money owed. No due date = due 30 days after the document date.
    public enum DueStatus
    {
        Overdue = 0,   // due date passed
        DueToday = 1,  // due today
        DueSoon = 2,   // due from today up to N days ahead
        Open = 3       // any due date: everything not fully paid
    }

    //=====Swift-=====
    public enum SwiftTransferStatus
    {
        Pending = 1,
        Received = 2,
        Cancelled = 3
    }

    //=====Document templates=====
    public enum TemplatePageSize
    {
        A4 = 1,
        Letter = 2
    }

    // Everything the user can put on a template page: a Document field, the items table, fixed text or an image.
    public enum TemplateElementKey
    {
        StaticText = 1,
        Image = 2,
        ItemsTable = 3,
        PaymentsTable = 4,
        AdjustmentsTable = 5,
        DocNumber = 10,
        DocType = 11,
        DocDate = 12,
        DocDue = 13,
        Reference = 14,
        Supplier = 15,
        Buyer = 16,
        Vessel = 17,
        Port = 18,
        Voyage = 19,
        Currency = 20,
        TotalAmount = 21,
        AdjustmentsTotal = 22,
        NetAmount = 23,
        TotalPaid = 24,
        RemainingBalance = 25,
        // Supplier and buyer details, from their Company records
        SupplierAddress = 26,
        SupplierCountry = 27,
        SupplierRegistrationNumber = 28,
        SupplierContactName = 29,
        BuyerAddress = 30,
        BuyerCountry = 31,
        BuyerRegistrationNumber = 32,
        BuyerContactName = 33,
        // Net amount written out, e.g. "Twelve Thousand US Dollars and Fifty Cents"
        AmountInWords = 34,
        // "Page X of Y"
        PageNumber = 35,
        // Supplier and buyer contact and bank, from their Company records
        SupplierEmail = 36,
        SupplierPhone = 37,
        SupplierBankDetails = 38,
        BuyerEmail = 39,
        BuyerPhone = 40,
        BuyerBankDetails = 41
    }

    public enum TemplateColumnKey
    {
        ProductName = 1,
        Quantity = 2,
        Unit = 3,
        UnitPrice = 4,
        LineTotal = 5,
        // Payments table
        PaymentDate = 20,
        PaymentMethod = 21,
        PaymentReference = 22,
        PaymentNote = 23,
        PaidAmount = 24,
        // Adjustments table
        AdjustmentDate = 30,
        AdjustmentReason = 31,
        AdjustmentAmount = 32
    }

    // Which pages an element prints on when the items run over several pages.
    public enum TemplatePageScope
    {
        All = 0,
        First = 1,
        Last = 2
    }

    public enum TemplateTextAlign
    {
        Left = 0,
        Center = 1,
        Right = 2
    }


    // ── Calendar ────────────────────────────────────────────────────────────
    public enum ReminderRepeat
    {
        None = 0,
        Days = 1,
        Weeks = 2,
        Months = 3,
        Years = 4
    }

    // What a calendar entry is — also the calendar's filters.
    public enum CalendarItemKind
    {
        DocumentDue = 1,
        VesselCertificate = 2,
        PersonCertificate = 3,
        Passport = 4,
        Contract = 5,
        CrewContract = 6,
        Voyage = 7,
        Reminder = 8
    }
    public class DomainEnums
    {
    }
}
