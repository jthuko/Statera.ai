// src/App.tsx
import { lazy, Suspense } from "react";
import { Routes, Route, Navigate } from "react-router-dom";

import { Demo, Inbox, Info, marketingOnly } from "./pages/Marketing";
import Landing from "./pages/Landing";
import RequireAuth from "./auth/RequireAuth";
import { UpgradeGate } from "./components/UpgradeGate";
import { FacilityProvider } from "./context/facility";

const DateProvider = lazy(() => import("./components/DateProvider"));
const Login = lazy(() => import("./pages/Login"));
const SignupPage = lazy(() => import("./pages/Signup"));
const TrialExpiredPage = lazy(() => import("./pages/TrialExpired"));
const BillingSuccessPage = lazy(() => import("./pages/BillingSuccess"));
const Dashboard = lazy(() => import("./pages/Dashboard"));
const Scheduler = lazy(() => import("./pages/Scheduler"));
const Staff = lazy(() => import("./pages/Staff"));
const StaffDetail = lazy(() => import("./pages/StaffDetail"));
const AppShell = lazy(() => import("./components/AppShell"));
const PortalShell = lazy(() => import("./components/PortalShell"));
const FacilitiesPage = lazy(() => import("./pages/Facilities"));
const ConstraintsRulesPage = lazy(() => import("./pages/constraints"));
const UnitsPage = lazy(() => import("./pages/units/_Page"));
const AssignmentsPage = lazy(() => import("./pages/assignments"));
const TimeOffPage = lazy(() => import("./pages/timeoff"));
const CoveragePage = lazy(() => import("./pages/coverage"));
const DemandTemplatesListPage = lazy(() => import("./pages/demand-templates"));
const DemandTemplateEditorPage = lazy(() => import("./pages/demand-templates/editor"));
const FacilityAdminPage = lazy(() => import("./pages/facilities/FacilityAdminPage"));
const ChatPage = lazy(() => import("./pages/ChatPage"));
const AdminTimeClock = lazy(() => import("./pages/AdminTimeClock"));
const OpenShiftsPage = lazy(() => import("./pages/OpenShifts"));
const PortalDashboard = lazy(() => import("./pages/portal/PortalDashboard"));
const PortalSchedule = lazy(() => import("./pages/portal/PortalSchedule"));
const PortalTimeOff = lazy(() => import("./pages/portal/PortalTimeOff"));
const PortalTimeClock = lazy(() => import("./pages/portal/PortalTimeClock"));
const PortalTimesheet = lazy(() => import("./pages/portal/PortalTimesheet"));
const PortalChat = lazy(() => import("./pages/portal/PortalChat"));
const PortalOpenShifts = lazy(() => import("./pages/portal/PortalOpenShifts"));
const PortalProfile = lazy(() => import("./pages/portal/PortalProfile"));

function RouteFallback() {
  return <div role="status" style={{ padding: 24 }}>Loading Statera&hellip;</div>;
}

export default function App() {
  return (
    <Suspense fallback={<RouteFallback />}>
      <Routes>
        <Route path="/demo" element={<Demo />} />
        <Route path="/leads" element={<Inbox />} />
        <Route path="/contact" element={<Info page="contact" />} />
        <Route path="/privacy" element={<Info page="privacy" />} />
        <Route path="/terms" element={<Info page="terms" />} />
        {/* ── Public ── */}
        <Route path="/" element={<Landing />} />
        <Route path="/login" element={<Login />} />
        {marketingOnly ? <>
          <Route path="/app/*" element={<Navigate to="/leads" replace />} />
          <Route path="*" element={<Navigate to="/demo" replace />} />
        </> : <>
        <Route path="/signup" element={<SignupPage />} />
        <Route path="/trial-expired" element={<TrialExpiredPage />} />
        <Route path="/billing/success" element={<BillingSuccessPage />} />

        {/* ── Staff Portal (staffOnly) ── */}
        <Route
          path="/portal"
          element={
            <RequireAuth staffOnly>
              <DateProvider>
                <PortalShell />
              </DateProvider>
            </RequireAuth>
          }
        >
          <Route index element={<PortalDashboard />} />
          <Route path="schedule" element={<PortalSchedule />} />
          <Route path="timeoff" element={<PortalTimeOff />} />
          <Route path="timeclock" element={<PortalTimeClock />} />
          <Route path="timesheet" element={<PortalTimesheet />} />
          <Route path="chat" element={<PortalChat />} />
          <Route path="open-shifts" element={<PortalOpenShifts />} />
          <Route path="profile" element={<PortalProfile />} />
          <Route path="*" element={<Navigate to="/portal" replace />} />
        </Route>

        {/* ── Admin layout ── */}
        <Route
          path="/app"
          element={
            <RequireAuth>
              <DateProvider>
                <FacilityProvider>
                  <AppShell />
                </FacilityProvider>
              </DateProvider>
            </RequireAuth>
          }
        >
          <Route index element={<Dashboard />} />
          <Route path="scheduler" element={<Scheduler />} />
          <Route path="staff" element={<Staff />} />
          <Route path="staff/:id" element={<StaffDetail />} />
          <Route path="facilities" element={<FacilitiesPage />} />
          <Route path="facilities/:facilityId" element={<FacilityAdminPage />} />
          <Route path="constraints" element={<ConstraintsRulesPage />} />
          <Route path="units" element={<UnitsPage />} />
          <Route path="assignments" element={<AssignmentsPage />} />
          <Route path="timeoff" element={<TimeOffPage />} />
          <Route path="coverage" element={<UpgradeGate><CoveragePage /></UpgradeGate>} />
          <Route path="chat" element={<UpgradeGate><ChatPage /></UpgradeGate>} />
          <Route path="timeclock" element={<AdminTimeClock />} />
          <Route path="open-shifts" element={<OpenShiftsPage />} />
          <Route path="demand-templates" element={<UpgradeGate><DemandTemplatesListPage /></UpgradeGate>} />
          <Route path="demand-templates/:id" element={<UpgradeGate><DemandTemplateEditorPage /></UpgradeGate>} />
          <Route path="dashboard" element={<Navigate to="/app" replace />} />
          <Route path="*" element={<Navigate to="/app/assignments" replace />} />
        </Route>

        {/* Final catch-all */}
        <Route path="*" element={<Navigate to="/" replace />} />
      </>}
      </Routes>
    </Suspense>
  );
}
