import { useContext } from "react";
import { AuthContext } from "./AuthContext";
import { hasGrowthAccess } from "./planAccess";

export function usePlanFeatures() {
  const ctx = useContext(AuthContext);
  const user = ctx?.user;

  const isGrowthPlus = hasGrowthAccess(user);

  return { isGrowthPlus };
}
