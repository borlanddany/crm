import { gql } from "@apollo/client";

// ── Domain types ───────────────────────────────────────────────────────────────

export interface Client {
  id: number;
  name: string;
  email: string;
  phone: string | null;
  company: string | null;
  departmentId: number;
}

export interface Product {
  id: number;
  name: string;
  sku: string;
  ownerClientId: number;
}

export type TicketStatus = "OPEN" | "IN_PROGRESS" | "RESOLVED" | "CLOSED";

export interface SupportTicket {
  id: number;
  clientId: number;
  productId: number | null;
  subject: string;
  description: string;
  status: TicketStatus;
  assignedToEmployeeId: number | null;
}

export interface Employee {
  id: number;
  name: string;
  email: string;
  departmentId: number;
  role: string;
}

export interface Department {
  id: number;
  name: string;
}

// ── Queries ────────────────────────────────────────────────────────────────────

export const GET_CLIENTS = gql`
  query GetClients {
    clients {
      id
      name
      email
      phone
      company
      departmentId
    }
  }
`;

export const GET_CLIENTS_BY_DEPARTMENT = gql`
  query GetClientsByDepartment($deptId: Int!) {
    clients(where: { departmentId: { eq: $deptId } }) {
      id
      name
      email
      phone
      company
      departmentId
    }
  }
`;

export const GET_TICKETS = gql`
  query GetTickets {
    tickets {
      id
      clientId
      productId
      subject
      description
      status
      assignedToEmployeeId
    }
  }
`;

export const GET_TICKETS_BY_STATUS = gql`
  query GetTicketsByStatus($status: TicketStatus!) {
    tickets(where: { status: { eq: $status } }) {
      id
      clientId
      productId
      subject
      status
      assignedToEmployeeId
    }
  }
`;

export const GET_DEPARTMENTS = gql`
  query GetDepartments {
    departments {
      id
      name
    }
  }
`;

export const GET_EMPLOYEES = gql`
  query GetEmployees {
    employees {
      id
      name
      email
      departmentId
      role
    }
  }
`;

// ── Mutations ──────────────────────────────────────────────────────────────────

export const CREATE_TICKET = gql`
  mutation CreateTicket($input: CreateTicketInput!) {
    createTicket(input: $input) {
      id
      subject
      status
      clientId
      productId
    }
  }
`;

export const UPDATE_TICKET_STATUS = gql`
  mutation UpdateTicketStatus($input: UpdateTicketStatusInput!) {
    updateTicketStatus(input: $input) {
      id
      status
    }
  }
`;
