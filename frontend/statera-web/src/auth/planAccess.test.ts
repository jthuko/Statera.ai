import { expect, test } from "vitest";
import { hasGrowthAccess } from "./planAccess";

test.each(["Cancelled", "Expired", "Unknown"])("denies %s even on Growth", planStatus => {
  expect(hasGrowthAccess({ planStatus, planTier: "Growth" })).toBe(false);
});
test("checks active plan tier", () => {
  expect(hasGrowthAccess({ planStatus: "Active", planTier: "Starter" })).toBe(false);
  expect(hasGrowthAccess({ planStatus: "Active", planTier: "Growth" })).toBe(true);
});
test("checks trial expiration", () => {
  expect(hasGrowthAccess({ planStatus: "Trial", trialEndsUtc: "2001-01-01T00:00:00Z" })).toBe(false);
  expect(hasGrowthAccess({ planStatus: "Trial", trialEndsUtc: "2099-01-01T00:00:00Z" })).toBe(true);
});
