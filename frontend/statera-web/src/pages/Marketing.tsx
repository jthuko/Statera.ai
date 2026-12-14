import { useEffect, useState } from "react";
import { Alert, Box, Button, Container, Paper, Stack, TextField, Typography } from "@mui/material";
import { Link, Navigate } from "react-router-dom";
import { useAuth } from "../auth/useAuth";
import api from "../api/axios";

export const marketingOnly = import.meta.env.VITE_MARKETING_ONLY !== "false";
const campaign = ["utm_source", "utm_medium", "utm_campaign", "utm_term", "utm_content"];
const query = new URLSearchParams(window.location.search);
const attribution = Object.fromEntries(["ref", ...campaign].map(key => {
  const value = query.get(key);
  const valid = value && (key === "ref" ? /^[a-zA-Z0-9_-]{1,48}$/.test(value) : value.length <= 120 && !/[\x00-\x1f]/.test(value));
  let current = valid ? value : "";
  try {
    if (current) sessionStorage.setItem("statera." + key, current);
    else current = sessionStorage.getItem("statera." + key) ?? "";
  } catch { /* Private browsers can still submit the current visit. */ }
  return [key.replace(/_(.)/g, (_, c) => c.toUpperCase()), current];
}));

function Frame({ title, children }: { title: string; children: React.ReactNode }) {
  useEffect(() => { document.title = title + " | Statera AI"; }, [title]);
  return <Box component="main" sx={{ minHeight: "100vh", bgcolor: "#091722", py: 5 }}>
    <Container maxWidth="sm">
      <Button component={Link} to="/" sx={{ color: "#67e2cf", mb: 2 }}>← Statera AI</Button>
      <Paper sx={{ p: { xs: 2.5, sm: 4 }, borderRadius: 3, overflowWrap: "anywhere" }}>
        <Stack spacing={2}>
          <Typography variant="h4" component="h1" fontWeight={700}>{title}</Typography>
          {children}
          <Stack direction="row" flexWrap="wrap">
            {["Demo","Contact","Privacy","Terms"].map(label =>
              <Button key={label} component={Link} to={"/" + label.toLowerCase()}>{label}</Button>)}
          </Stack>
        </Stack>
      </Paper>
    </Container>
  </Box>;
}

const fields = [
  ["fullName", "Full name", "text", 100], ["email", "Business email", "email", 254],
  ["phone", "Phone number", "tel", 32], ["facility", "Facility name", "text", 150],
  ["facilityType", "Facility type", "text", 80], ["employees", "Number of employees", "number", 7],
  ["message", "Message (optional)", "text", 1000], ["ref", "Marketer referral code (optional)", "text", 48],
] as const;

export function Demo() {
  const [state, set] = useState("");
  async function send(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (state === "busy") return;
    const data = Object.fromEntries(new FormData(event.currentTarget));
    set("busy");
    try {
      await api.post("/leads", { ...attribution, ...data, employees: Number(data.employees) });
      set("done");
    } catch (error: any) {
      set(error.response?.status === 429 ? "Please wait a minute and try again." :
        error.response?.status === 400 ? "Check your email, phone number and referral code." :
        "We could not save your request. Please try again.");
    }
  }
  return <Frame title="Request a Demo">
    {state === "done" ? <Alert severity="success">Thanks! We received your request and will contact you about a demo.</Alert> :
      <Stack component="form" onSubmit={send} spacing={2}>
        <Typography>Tell us about your scheduling needs. Use business details only. Do not include patient or staff information.</Typography>
        {fields.map(([name, label, type, maxLength]) =>
          <TextField key={name} name={name} label={label} type={type} required={name !== "ref" && name !== "message"}
            defaultValue={name === "ref" ? attribution.ref : ""} multiline={name === "message"}
            inputProps={{ maxLength, ...(type === "number" ? { min: 1, max: 1000000 } : {}),
              ...(name === "ref" ? { pattern: "[A-Za-z0-9_\\-]{0,48}" } : {}) }} />)}
        <input name="website" hidden tabIndex={-1} autoComplete="off" />
        <Typography variant="body2">We use your details to follow up. Read our <Link to="/privacy">privacy policy</Link>.</Typography>
        {state && state !== "busy" && <Alert severity="error">{state}</Alert>}
        <Button type="submit" variant="contained" disabled={state === "busy"}>Send request</Button>
      </Stack>}
  </Frame>;
}

export function Info({ page }: {page: "contact" | "privacy" | "terms"}) {
  const [title, ...paragraphs] = {
    contact: ["Contact Statera AI", "Interested in scheduling software for your facility? Send a demo request with your questions. For privacy requests, include only the business contact information needed to identify your submission."],
    privacy: ["Privacy Policy", "We collect the business details and message you submit to respond to your inquiry. We store referral codes and campaign tags in this browser tab and save them with your request to identify how you found us.",
      "Authorized administrators can review submissions. Hosting providers process the data to operate the site. Please do not submit patient information. To request access, correction or removal, use Contact and describe your request in the message field."],
    terms: ["Terms and Conditions", "This website provides scheduling product information and demo requests. Use accurate business information and submit only information you are authorized to share.",
      "A demo request does not create a subscription or guarantee access, pricing or availability. Do not submit patient data, misuse forms or attempt unauthorized access. Product examples do not replace professional staffing or compliance decisions."],
  }[page];
  return <Frame title={title}>{paragraphs.map(p => <Typography key={p}>{p}</Typography>)}
    <Button component={Link} variant="contained" to="/demo">Request a Demo</Button></Frame>;
}

type Lead = Record<string, string> & { id: string; status: string };
export function Inbox() {
  const { user, loading, logout } = useAuth();
  const [rows, setRows] = useState<Lead[]>([]);
  const [page, setPage] = useState(0);
  const [error, setError] = useState(false);
  useEffect(() => {
    let active = true;
    if (user?.systemRole === "Owner") {
      setError(false);
      api.get<Lead[]>("/leads", { params: { page } }).then(r => { if (active) setRows(r.data); })
        .catch(() => { if (active) setError(true); });
    }
    return () => { active = false; };
  }, [page, user]);
  if (loading) return null;
  if (user?.systemRole !== "Owner") return <Navigate to="/login" replace />;
  async function update(id: string, status: string) {
    try {
      await api.patch("/leads/" + id, { status });
      setRows(list => list.map(row => row.id === id ? { ...row, status } : row));
      setError(false);
    } catch { setError(true); }
  }
  return <Frame title="Demo requests">
    <Button onClick={logout}>Sign out</Button>
    {error && <Alert severity="error">Unable to load or save requests.</Alert>}
    {!rows.length && !error && <Typography>No requests on this page.</Typography>}
    {rows.map(row => <Paper variant="outlined" sx={{ p: 2 }} key={row.id}>
      {Object.entries(row).filter(([key, value]) => value && !["id","status"].includes(key))
        .map(([key, value]) => <Typography key={key}><b>{key}</b> {value}</Typography>)}
      <label>Status <select value={row.status} onChange={e => update(row.id, e.target.value)}>
        {["New", "Contacted", "Scheduled", "Closed"].map(s => <option key={s}>{s}</option>)}
      </select></label>
    </Paper>)}
    <Button disabled={!page} onClick={() => setPage(page - 1)}>Previous</Button>
    <Button disabled={rows.length < 50} onClick={() => setPage(page + 1)}>Next</Button>
  </Frame>;
}

