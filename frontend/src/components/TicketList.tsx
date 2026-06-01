import type { SupportTicket } from "@/graphql/queries";

const STATUS_COLORS: Record<string, string> = {
  OPEN: "#2563eb",
  IN_PROGRESS: "#d97706",
  RESOLVED: "#16a34a",
  CLOSED: "#64748b",
};

interface TicketListProps {
  tickets: SupportTicket[];
}

export function TicketList({ tickets }: TicketListProps) {
  if (tickets.length === 0) {
    return <p style={{ color: "#64748b" }}>No tickets found.</p>;
  }

  return (
    <div style={{ overflowX: "auto" }}>
      <table style={{ width: "100%", borderCollapse: "collapse", background: "#fff", borderRadius: "8px", boxShadow: "0 1px 3px rgba(0,0,0,.1)" }}>
        <thead>
          <tr style={{ background: "#f1f5f9", textAlign: "left" }}>
            <th style={thStyle}>ID</th>
            <th style={thStyle}>Subject</th>
            <th style={thStyle}>Status</th>
            <th style={thStyle}>Client ID</th>
            <th style={thStyle}>Product ID</th>
            <th style={thStyle}>Assigned To</th>
          </tr>
        </thead>
        <tbody>
          {tickets.map((t, i) => (
            <tr key={t.id} style={{ background: i % 2 === 0 ? "#fff" : "#f8fafc" }}>
              <td style={tdStyle}>{t.id}</td>
              <td style={tdStyle}>{t.subject}</td>
              <td style={tdStyle}>
                <span style={{
                  display: "inline-block",
                  padding: "0.2rem 0.6rem",
                  borderRadius: "9999px",
                  fontSize: "0.75rem",
                  fontWeight: 600,
                  background: `${STATUS_COLORS[t.status] ?? "#64748b"}20`,
                  color: STATUS_COLORS[t.status] ?? "#64748b",
                }}>
                  {t.status.replace("_", " ")}
                </span>
              </td>
              <td style={tdStyle}>{t.clientId}</td>
              <td style={tdStyle}>{t.productId ?? "—"}</td>
              <td style={tdStyle}>{t.assignedToEmployeeId ?? "—"}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

const thStyle: React.CSSProperties = {
  padding: "0.75rem 1rem",
  fontWeight: 600,
  fontSize: "0.875rem",
  color: "#475569",
  borderBottom: "1px solid #e2e8f0",
};

const tdStyle: React.CSSProperties = {
  padding: "0.75rem 1rem",
  fontSize: "0.875rem",
  color: "#334155",
  borderBottom: "1px solid #f1f5f9",
};

export default TicketList;
