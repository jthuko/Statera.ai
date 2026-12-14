const growthTiers = new Set(["Growth", "Scale", "Enterprise"]);

export function hasGrowthAccess(user?: {
  planStatus?: string | null;
  planTier?: string | null;
  trialEndsUtc?: string | null;
} | null) {
  if (user?.planStatus === "Trial") {
    return !user.trialEndsUtc || Date.parse(user.trialEndsUtc) > Date.now();
  }
  return user?.planStatus === "Active" && growthTiers.has(user.planTier ?? "");
}
