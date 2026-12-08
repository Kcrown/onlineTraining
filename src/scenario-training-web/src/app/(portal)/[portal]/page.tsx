"use client";

import { useEffect, useState } from "react";
import DesignerWorkspace from "@/components/designer-workspace";
import {
  AuditWorkspace,
  OrganisationWorkspace,
  ReportsWorkspace,
  TraineeWorkspace,
  TrainerWorkspace,
} from "@/components/portal-workspaces";

export default function PortalPage({
  params,
}: {
  params: Promise<{ portal: string }>;
}) {
  const [portal, setPortal] = useState("");
  useEffect(() => {
    params.then((value) => setPortal(value.portal));
  }, [params]);
  if (portal === "designer") return <DesignerWorkspace />;
  if (portal === "trainee") return <TraineeWorkspace />;
  if (portal === "trainer") return <TrainerWorkspace />;
  if (portal === "reports") return <ReportsWorkspace />;
  if (portal === "audit") return <AuditWorkspace />;
  if (portal === "organisation") return <OrganisationWorkspace />;
  return null;
}
