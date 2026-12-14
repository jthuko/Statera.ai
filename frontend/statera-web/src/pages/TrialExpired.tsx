import { useState } from "react";
import { Box, Button, Chip, CircularProgress, Paper, Stack, Typography } from "@mui/material";
import LockOutlinedIcon from "@mui/icons-material/LockOutlined";
import CheckCircleOutlineIcon from "@mui/icons-material/CheckCircleOutline";
import { useAuth } from "../auth/useAuth";
import api from "../api/axios";
import StateraLogo from "../assets/statera-logo.png";

const PLAN_FEATURES = [
  "Unlimited staff scheduling",
  "AI-powered shift suggestions",
  "Time clock & timesheets",
  "Staff portal & self-service",
  "Demand templates",
  "Open shift marketplace",
  "Payroll integrations (Gusto, QuickBooks)",
  "Chat & messaging",
  "Analytics & reports",
];

export default function TrialExpiredPage() {
  const { logout, user } = useAuth();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleUpgrade() {
    if (user?.facilityIds?.length !== 1) {
      setError("Billing requires one assigned facility. Contact support to select the billing account.");
      return;
    }
    setLoading(true);
    setError(null);
    try {
      const res = await api.post<{ url: string }>("/billing/checkout-session", null, { params: { facilityId: user.facilityIds[0], plan: "Growth" } });
      window.location.href = res.data.url;
    } catch {
      setError("Something went wrong. Please try again or contact hello@statera.ai.");
      setLoading(false);
    }
  }

  return (
    <Box
      sx={{
        minHeight: "100vh",
        background: "linear-gradient(135deg, #0f172a 0%, #1e293b 100%)",
        display: "flex",
        alignItems: "center",
        justifyContent: "center",
        p: 2,
      }}
    >
      <Paper
        elevation={0}
        sx={{
          p: { xs: 3, sm: 5 },
          width: "100%",
          maxWidth: 520,
          borderRadius: 3,
          border: "1px solid",
          borderColor: "divider",
          textAlign: "center",
        }}
      >
        <Box
          component="img"
          src={StateraLogo}
          alt="Statera"
          sx={{
            width: 200,
            height: "auto",
            objectFit: "contain",
            display: "block",
            mx: "auto",
            mb: 2,
            filter: "drop-shadow(0 0 12px rgba(59,130,246,0.25))",
          }}
        />
        {/* Lock icon */}
        <Box
          sx={{
            width: 72,
            height: 72,
            borderRadius: "50%",
            background: "linear-gradient(135deg, #3b82f6, #8b5cf6)",
            display: "flex",
            alignItems: "center",
            justifyContent: "center",
            mx: "auto",
            mb: 3,
          }}
        >
          <LockOutlinedIcon sx={{ fontSize: 36, color: "#fff" }} />
        </Box>

        <Typography variant="h5" fontWeight={800} gutterBottom>
          Your free trial has ended
        </Typography>
        <Typography variant="body1" color="text.secondary" sx={{ mb: 3 }}>
          Upgrade to keep your schedules, staff data, and settings — nothing is deleted.
        </Typography>

        {/* Pricing card */}
        <Box
          sx={{
            border: "2px solid",
            borderColor: "primary.main",
            borderRadius: 2,
            p: 3,
            mb: 3,
            background: "rgba(59,130,246,0.05)",
          }}
        >
          <Chip label="Growth Plan" color="primary" size="small" sx={{ mb: 1.5 }} />
          <Typography variant="h4" fontWeight={800}>
            $199
            <Typography component="span" variant="body1" color="text.secondary" fontWeight={400}>
              /month
            </Typography>
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            Up to 3 facilities · up to 150 staff · Cancel any time
          </Typography>

          <Stack spacing={1} alignItems="flex-start" sx={{ textAlign: "left" }}>
            {PLAN_FEATURES.map((f) => (
              <Stack key={f} direction="row" spacing={1} alignItems="center">
                <CheckCircleOutlineIcon sx={{ fontSize: 18, color: "primary.main" }} />
                <Typography variant="body2">{f}</Typography>
              </Stack>
            ))}
          </Stack>
        </Box>

        {error && (
          <Typography variant="body2" color="error" sx={{ mb: 1.5 }}>
            {error}
          </Typography>
        )}

        <Button
          variant="contained"
          size="large"
          fullWidth
          onClick={handleUpgrade}
          disabled={loading}
          sx={{
            py: 1.5,
            fontWeight: 700,
            mb: 1.5,
            background: "linear-gradient(135deg, #3b82f6, #8b5cf6)",
            "&:hover": { background: "linear-gradient(135deg, #2563eb, #7c3aed)" },
          }}
        >
          {loading ? <CircularProgress size={22} sx={{ color: "#fff" }} /> : "Upgrade now — Pay with card"}
        </Button>

        <Button
          variant="text"
          size="small"
          onClick={logout}
          sx={{ color: "text.secondary" }}
        >
          Sign out
        </Button>
      </Paper>
    </Box>
  );
}
