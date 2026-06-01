import type { Meta, StoryObj } from "@storybook/react";
import { ClientList } from "../components/ClientList";
import type { Client } from "../graphql/queries";

const sampleClients: Client[] = [
  {
    id: 1,
    name: "Acme Corp",
    email: "contact@acme.example",
    phone: "+1-555-0101",
    company: "Acme Corporation",
    departmentId: 1,
  },
  {
    id: 2,
    name: "Globex Industries",
    email: "info@globex.example",
    phone: "+1-555-0202",
    company: "Globex Industries Ltd.",
    departmentId: 2,
  },
  {
    id: 3,
    name: "Initech Solutions",
    email: "sales@initech.example",
    phone: null,
    company: null,
    departmentId: 1,
  },
];

const meta = {
  title: "Components/ClientList",
  component: ClientList,
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Renders a table of CRM clients. Handles empty state gracefully.",
      },
    },
  },
  tags: ["autodocs"],
} satisfies Meta<typeof ClientList>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {
  args: {
    clients: sampleClients,
  },
};

export const Empty: Story = {
  args: {
    clients: [],
  },
};

export const SingleClient: Story = {
  args: {
    clients: [sampleClients[0]!],
  },
};

export const ManyClients: Story = {
  args: {
    clients: Array.from({ length: 20 }, (_, i) => ({
      id: i + 1,
      name: `Client ${i + 1}`,
      email: `client${i + 1}@example.com`,
      phone: i % 3 === 0 ? null : `+1-555-${String(i + 1).padStart(4, "0")}`,
      company: i % 4 === 0 ? null : `Company ${i + 1}`,
      departmentId: (i % 5) + 1,
    })),
  },
};
