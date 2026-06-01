---
sidebar_position: 2
title: Queries
---

# GraphQL Queries

All queries require `Authorization: Bearer <token>`. Filtering and sorting are optional on all queries.

---

## clients

Returns all clients. Supports filtering by any field and sorting.

**Signature**
```graphql
clients(
  where: ClientFilterInput
  order: [ClientSortInput!]
): [Client!]!
```

**Example — all clients**
```graphql
query GetAllClients {
  clients {
    id
    name
    email
    phone
    company
    departmentId
  }
}
```

**Example — filter by department, sort by name**
```graphql
query GetClientsByDepartment {
  clients(
    where: { departmentId: { eq: 1 } }
    order: [{ name: ASC }]
  ) {
    id
    name
    phone
  }
}
```

**Example — search by company**
```graphql
query SearchClientsByCompany {
  clients(where: { company: { contains: "Acme" } }) {
    id
    name
    company
    email
  }
}
```

---

## tickets

Returns all support tickets. Supports filtering by status, clientId, productId, subject, and assignedToEmployeeId.

**Signature**
```graphql
tickets(
  where: TicketFilterInput
  order: [TicketSortInput!]
): [SupportTicket!]!
```

**Example — open tickets for an employee**
```graphql
query GetOpenTicketsForEmployee {
  tickets(
    where: {
      and: [
        { status: { eq: OPEN } }
        { assignedToEmployeeId: { eq: 2 } }
      ]
    }
    order: [{ id: DESC }]
  ) {
    id
    subject
    status
    clientId
    productId
  }
}
```

**Example — multiple status values**
```graphql
query GetActiveTickets {
  tickets(where: { status: { in: [OPEN, IN_PROGRESS] } }) {
    id
    subject
    status
    description
    assignedToEmployeeId
  }
}
```

---

## products

Returns all products. Supports filtering by name, SKU, and owner client.

**Signature**
```graphql
products(where: ProductFilterInput): [Product!]!
```

**Example**
```graphql
query GetProductsForClient {
  products(where: { ownerClientId: { eq: 1 } }) {
    id
    name
    sku
  }
}
```

---

## employees

Returns all employees. Supports filtering by department, role, name, and email.

**Signature**
```graphql
employees(where: EmployeeFilterInput): [Employee!]!
```

**Example**
```graphql
query GetEmployeesByDepartment {
  employees(where: { departmentId: { eq: 2 } }) {
    id
    name
    email
    role
  }
}
```

---

## departments

Returns all departments. Supports filtering by id and name.

**Signature**
```graphql
departments(where: DepartmentFilterInput): [Department!]!
```

**Example**
```graphql
query GetDepartments {
  departments {
    id
    name
  }
}
```

---

## Filter input reference

### Scalar filters

| Operator | Type | Description |
|----------|------|-------------|
| `eq` | any | Equals |
| `neq` | any | Not equals |
| `gt` / `gte` | Int | Greater than (or equal) |
| `lt` / `lte` | Int | Less than (or equal) |
| `in` / `nin` | [T] | In / not in list |
| `contains` | String | Case-insensitive substring |
| `startsWith` | String | Prefix match |
| `endsWith` | String | Suffix match |

### Logical operators

Combine filters with `and: [...]` or `or: [...]` at any level.
