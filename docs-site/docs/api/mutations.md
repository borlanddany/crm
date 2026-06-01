---
sidebar_position: 3
title: Mutations
---

# GraphQL Mutations

All mutations require `Authorization: Bearer <token>` and the `perm:tickets.manage` permission.

---

## createTicket

Creates a new support ticket with status `OPEN`.

**Signature**
```graphql
createTicket(input: CreateTicketInput!): SupportTicket!
```

**Input fields**

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `clientId` | `Int!` | Yes | ID of the client who raised the ticket |
| `productId` | `Int!` | Yes | ID of the product the ticket relates to |
| `subject` | `String!` | Yes | Short summary (shown in ticket lists) |
| `description` | `String!` | Yes | Full problem description |
| `assignedToEmployeeId` | `Int` | No | Employee to assign immediately |

**Example**
```graphql
mutation CreateSupportTicket {
  createTicket(input: {
    clientId: 1
    productId: 1
    subject: "Cannot export data to CSV"
    description: "The export button on the reports page throws a 500 error."
    assignedToEmployeeId: 2
  }) {
    id
    subject
    status
    clientId
    productId
    assignedToEmployeeId
  }
}
```

**Response**
```json
{
  "data": {
    "createTicket": {
      "id": 51,
      "subject": "Cannot export data to CSV",
      "status": "OPEN",
      "clientId": 1,
      "productId": 1,
      "assignedToEmployeeId": 2
    }
  }
}
```

---

## updateTicketStatus

Updates the status of an existing support ticket.

**Signature**
```graphql
updateTicketStatus(input: UpdateTicketStatusInput!): SupportTicket!
```

**Input fields**

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `id` | `Int!` | Yes | Ticket ID to update |
| `status` | `TicketStatus!` | Yes | New status value |

**Valid status transitions**

```mermaid
stateDiagram-v2
    [*] --> OPEN : createTicket
    OPEN --> IN_PROGRESS
    IN_PROGRESS --> RESOLVED
    RESOLVED --> CLOSED
    OPEN --> CLOSED
```

**Example — escalate to IN_PROGRESS**
```graphql
mutation EscalateTicket {
  updateTicketStatus(input: { id: 1, status: IN_PROGRESS }) {
    id
    status
  }
}
```

**Example — resolve**
```graphql
mutation ResolveTicket {
  updateTicketStatus(input: { id: 1, status: RESOLVED }) {
    id
    status
  }
}
```

**Example — close**
```graphql
mutation CloseTicket {
  updateTicketStatus(input: { id: 1, status: CLOSED }) {
    id
    status
  }
}
```

**Response**
```json
{
  "data": {
    "updateTicketStatus": {
      "id": 1,
      "status": "IN_PROGRESS"
    }
  }
}
```

---

## TicketStatus enum values

| Value | Meaning |
|-------|---------|
| `OPEN` | Newly created, not yet actioned |
| `IN_PROGRESS` | Assigned and being worked on |
| `RESOLVED` | Fix applied, awaiting confirmation |
| `CLOSED` | Confirmed resolved or cancelled |
