-- DClutter API — MySQL/TiDB schema
-- Target database: shiva (created if missing; no other database is touched).
-- Safe to re-run: every statement uses CREATE ... IF NOT EXISTS.

CREATE DATABASE IF NOT EXISTS shiva CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci;
USE shiva;

-- ----------------------------------------------------------------------------
-- Users
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Tbl_UserID (
    User_ID            INT          NOT NULL,
    User_DisplayName   VARCHAR(200),
    User_Name          VARCHAR(150),
    User_Email         VARCHAR(200),
    User_Password      VARCHAR(256),
    is_UserID_Active   TINYINT(1)   NOT NULL DEFAULT 1,
    PRIMARY KEY (User_ID),
    KEY ix_user_name  (User_Name),
    KEY ix_user_email (User_Email)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ----------------------------------------------------------------------------
-- Item types & variants (one logical set per user)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Tbl_ItemType_User (
    ItemType_ID         BIGINT      NOT NULL,
    UserID_ItemTypeID   INT         NOT NULL,
    ItemType            VARCHAR(100),
    ItemType_isActive   TINYINT(1)  NOT NULL DEFAULT 1,
    PRIMARY KEY (ItemType_ID, UserID_ItemTypeID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_ItemType_Variant_User (
    ItemType_Variant_ID         BIGINT      NOT NULL,
    UserID_ItemType_VariantID   INT         NOT NULL,
    ItemType_ID                 BIGINT      NOT NULL,
    Variant_Name                VARCHAR(150),
    Variant_IsActive            TINYINT(1)  NOT NULL DEFAULT 1,
    Variant_IsDeleted           TINYINT(1)  NOT NULL DEFAULT 0,
    PRIMARY KEY (ItemType_Variant_ID, UserID_ItemType_VariantID),
    KEY ix_variant_type (ItemType_ID, UserID_ItemType_VariantID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ----------------------------------------------------------------------------
-- Base item table
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Tbl_Item_User (
    ItemID                 BIGINT      NOT NULL,
    ItemID_UserID          INT         NOT NULL,
    Item_Description       TEXT,
    Item_ShortDescription  VARCHAR(500),
    ItemTypeID             BIGINT,
    ItemTypeVariantID      BIGINT,
    Item_IsActive          TINYINT(1)  DEFAULT 1,
    Item_IsDeleted         TINYINT(1)  DEFAULT 0,
    Item_CreatedDate       DATETIME,
    Item_LastUpdatedDate   DATETIME,
    PRIMARY KEY (ItemID),
    KEY ix_item_user (ItemID_UserID),
    KEY ix_item_type (ItemTypeID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ----------------------------------------------------------------------------
-- Activity extension tables
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Activity_PhoneCall_User (
    PhoneCallID                BIGINT  NOT NULL,
    PhoneCallID_UserID         INT     NOT NULL,
    ItemID                     BIGINT,
    ItemID_UserID              INT,
    PhoneNumberID              BIGINT,
    PhoneNumberID_UserID       INT,
    PhoneCall_CreatedDate      DATETIME,
    PhoneCall_LastUpdatedDate  DATETIME,
    PRIMARY KEY (PhoneCallID),
    KEY ix_phonecall_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Activity_OnlineMeeting_User (
    MeetingID                BIGINT  NOT NULL,
    MeetingID_UserID         INT     NOT NULL,
    ItemID                   BIGINT,
    ItemID_UserID            INT,
    Meeting_Platform         VARCHAR(100),
    Meeting_Link             VARCHAR(500),
    Meeting_IDNumber         VARCHAR(100),
    Meeting_Password         VARCHAR(200),
    Meeting_CreatedDate      DATETIME,
    Meeting_LastUpdatedDate  DATETIME,
    PRIMARY KEY (MeetingID),
    KEY ix_meeting_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Activity_Schedule_User (
    ActivityScheduleID         BIGINT  NOT NULL,
    ActivityScheduleID_UserID  INT     NOT NULL,
    ItemID                     BIGINT,
    ItemID_UserID              INT,
    Schedule_FromDateTime      DATETIME,
    Schedule_ToDateTime        DATETIME,
    Schedule_IsFullDayEvent    TINYINT(1),
    Schedule_IsRange           TINYINT(1),
    Schedule_IsTimePresent     TINYINT(1),
    Schedule_CreatedDate       DATETIME,
    Schedule_LastUpdatedDate   DATETIME,
    PRIMARY KEY (ActivityScheduleID),
    KEY ix_schedule_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ----------------------------------------------------------------------------
-- Generic / resource extension tables
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Generic_Note_User (
    NoteID                BIGINT  NOT NULL,
    NoteID_UserID         INT     NOT NULL,
    ItemID                BIGINT,
    ItemID_UserID         INT,
    Notes                 TEXT,
    Note_CreatedDate      DATETIME,
    Note_LastUpdatedDate  DATETIME,
    PRIMARY KEY (NoteID),
    KEY ix_note_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Resource_Hyperlink_User (
    HyperLinkID                BIGINT  NOT NULL,
    HyperLinkID_UserID         INT     NOT NULL,
    ItemID                     BIGINT,
    ItemID_UserID              INT,
    Hyperlink_URL              VARCHAR(1000),
    Hyperlink_Description      VARCHAR(500),
    Hyperlink_CreatedDate      DATETIME,
    Hyperlink_LastUpdatedDate  DATETIME,
    PRIMARY KEY (HyperLinkID),
    KEY ix_hyperlink_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Resource_Contact_User (
    ContactID                   BIGINT  NOT NULL,
    ContactID_UserID            INT     NOT NULL,
    ItemID                      BIGINT,
    ItemID_UserID               INT,
    Contact_IsEmergencyContact  TINYINT(1),
    Contact_IsPersonal          TINYINT(1),
    Contact_CreatedDate         DATETIME,
    Contact_LastUpdatedDate     DATETIME,
    PRIMARY KEY (ContactID),
    KEY ix_contact_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Resource_PhoneNumber_User (
    PhoneNumberID                BIGINT  NOT NULL,
    PhoneNumberID_UserID         INT     NOT NULL,
    ItemID                       BIGINT,
    ItemID_UserID                INT,
    PhoneNumber                  VARCHAR(50),
    CountryID                    INT,
    PhoneNumber_IsPrimary        TINYINT(1),
    PhoneNumber_IsWork           TINYINT(1),
    PhoneNumber_IsActive         TINYINT(1)  DEFAULT 1,
    PhoneNumber_CreatedDate      DATETIME,
    PhoneNumber_LastUpdatedDate  DATETIME,
    PRIMARY KEY (PhoneNumberID),
    KEY ix_phone_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Resource_Email_User (
    EmailID                BIGINT  NOT NULL,
    EmailID_UserID         INT     NOT NULL,
    ItemID                 BIGINT,
    ItemID_UserID          INT,
    Email_Address          VARCHAR(256),
    Email_IsPrimary        TINYINT(1),
    Email_Sequence         INT,
    Email_IsActive         TINYINT(1)  DEFAULT 1,
    Email_IsWork           TINYINT(1),
    Email_CreatedDate      DATETIME,
    Email_LastUpdatedDate  DATETIME,
    PRIMARY KEY (EmailID),
    KEY ix_email_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Resource_Credential_User (
    CredentialID                BIGINT  NOT NULL,
    CredentialID_UserID         INT     NOT NULL,
    ItemID                      BIGINT,
    ItemID_UserID               INT,
    Username                    VARCHAR(200),
    Password_Encrypted          VARBINARY(2048),
    Email                       VARBINARY(2048),
    PIN_Encrypted               VARBINARY(2048),
    MobileNumber                VARCHAR(50),
    Credential_CreatedDate      DATETIME,
    Credential_LastUpdatedDate  DATETIME,
    PRIMARY KEY (CredentialID),
    KEY ix_credential_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Resource_Entity_User (
    EntityID                BIGINT  NOT NULL,
    EntityID_UserID         INT     NOT NULL,
    ItemID                  BIGINT,
    ItemID_UserID           INT,
    Website_URL             VARCHAR(500),
    Availability_Hours      VARCHAR(200),
    Entity_CreatedDate      DATETIME,
    Entity_LastUpdatedDate  DATETIME,
    PRIMARY KEY (EntityID),
    KEY ix_entity_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Resource_Location_User (
    LocationID                BIGINT  NOT NULL,
    LocationID_UserID         INT     NOT NULL,
    ItemID                    BIGINT,
    ItemID_UserID             INT,
    Location_MapsLink         VARCHAR(1000),
    Location_Latitude         DECIMAL(12, 7),
    Location_Longitude        DECIMAL(12, 7),
    Location_Directions       TEXT,
    Location_Keywords         VARCHAR(500),
    Location_CreatedDate      DATETIME,
    Location_LastUpDatedDate  DATETIME,
    PRIMARY KEY (LocationID),
    KEY ix_location_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_ItemExt_Resource_Address_User (
    AddressID                BIGINT  NOT NULL,
    AddressID_UserID         INT     NOT NULL,
    ItemID                   BIGINT,
    ItemID_UserID            INT,
    HouseFlat_Number         VARCHAR(100),
    BuildingName             VARCHAR(200),
    Area                     VARCHAR(200),
    Street                   VARCHAR(200),
    City                     VARCHAR(100),
    State                    VARCHAR(100),
    PostalCode               VARCHAR(20),
    Country                  VARCHAR(100),
    Address_IsPrimary        TINYINT(1),
    Address_IsActive         TINYINT(1)  DEFAULT 1,
    Address_Sequence         INT,
    Address_CreatedDate      DATETIME,
    Address_LastUpdatedDate  DATETIME,
    PRIMARY KEY (AddressID),
    KEY ix_address_item (ItemID, ItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ----------------------------------------------------------------------------
-- Lists
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Tbl_List_User (
    List_ID          BIGINT      NOT NULL,
    List_Name        VARCHAR(300),
    UserID_ListID    INT         NOT NULL,
    Created_Date     DATETIME,
    LastUsed_Date    DATETIME,
    List_Is_Deleted  TINYINT(1)  NOT NULL DEFAULT 0,
    List_is_Active   TINYINT(1)  NOT NULL DEFAULT 1,
    List_Sequence    INT,
    PRIMARY KEY (List_ID),
    KEY ix_list_user (UserID_ListID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Tbl_List_Item_User (
    ListItemID         BIGINT  NOT NULL,
    ListItemID_UserID  INT     NOT NULL,
    List_ID            BIGINT  NOT NULL,
    ListItem_Sequence  INT,
    PRIMARY KEY (List_ID, ListItemID, ListItemID_UserID),
    KEY ix_listitem_item (ListItemID, ListItemID_UserID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ----------------------------------------------------------------------------
-- Activity log
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Tbl_ActivityLog_2 (
    log_id            INT  NOT NULL AUTO_INCREMENT,
    activity_id       INT,
    user_id           INT,
    `date`            DATETIME,
    duration_minutes  INT,
    notes             TEXT,
    created_at        DATETIME,
    PRIMARY KEY (log_id),
    KEY ix_activitylog_user (user_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
