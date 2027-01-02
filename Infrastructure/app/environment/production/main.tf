module "database" {
  source = "../../modules/database"

  prefix              = local.prefix
  db_identifier       = var.db_identifier
  snapshot_identifier = var.db_snapshot_identifier

  db_password = var.db_password
  db_username = var.db_username

  allocated_storage = var.db_allocated_storage
  storage_type      = var.db_storage_type
  storage_encrypted = var.db_storage_encrypted
  db_engine         = var.db_engine
  db_inst_class     = var.db_inst_class
  db_version        = var.db_version

  automatedbackup_retention_period = var.db_automatedbackup_retention_period
  ondel_delete_backup              = var.db_ondel_delete_backup
  ondel_skip_finalsnapshot         = var.db_ondel_skip_finalsnapshot

  publicity = var.db_publicity
  multi_az  = var.db_multi_az


  subnetgroup_name  = module.network.db_subnet_group_name
  security_group_id = module.network.database_sg_id
}

module "appconfig" {
  source           = "../../modules/appconfig"
  database_address = module.database.db_address
  prefix           = local.prefix
}


module "compute" {
  source                   = "../../modules/compute"
  prefix                   = local.prefix
  environment              = var.environment
  task_cpu                 = var.task_cpu
  task_memory              = var.task_memory
  execution_role_arn       = module.iam.execution_role_arn
  task_role_arn            = module.iam.task_role_arn
  image                    = data.aws_ecr_image.latest.image_uri
  databaseUser             = var.db_username
  db_password_secret_arn   = module.secret_manager.db_password_secretARN
  task_count               = var.task_count
  task_publicity           = var.task_publicity
  target_Cpu_percent       = var.target_Cpu_percent
  autoscaling_max_capacity = var.autoscaling_max_capacity
  autoscaling_min_capacity = var.autoscaling_min_capacity
  scale_in_cooldown        = var.scale_in_cooldown
  scale_out_cooldown       = var.scale_out_cooldown

  appConfigApplicationId = module.appconfig.appconfig_application_id
  appConfigEnvironmentId = module.appconfig.appconfig_environment_id
  appConfigProfileId     = module.appconfig.appconfig_profile_id
  app_subnets_id         = module.network.application_subnet_ids
  app_security_group_id  = module.network.application_sg_id


  public_subnets_ids         = module.network.public_subnet_ids
  alb_security_group_id      = module.network.alb_sg_id
  vpc_id                     = module.network.vpc_id
  tg_protocol                = var.tg_protocol
  alb_healthcheck_path       = var.alb_healthcheck_path
  alb_healthcheck_statuscode = var.alb_healthcheck_statuscode
  alb_listen_protocol        = var.alb_listen_protocol
  routes                     = var.routes


  depends_on = [
    module.database,
    module.appconfig,
    module.secret_manager
  ]
}

module "network" {
  source                = "../../modules/network"
  prefix                = local.prefix
  vpc_cidr              = var.vpc_cidr
  alb_listen_ports      = [for p in keys(var.routes) : tonumber(p)]
  container_ports       = distinct(values(var.routes))
  db_port               = var.db_port
  services_endpoint     = var.services_endpoint
  no_availability_zones = var.no_availability_zones

}

module "iam" {
  source                 = "../../modules/iam"
  prefix                 = local.prefix
  environment            = var.environment
  region                 = var.region
  ecr_repository_ARN     = data.aws_ecr_repository.ecr_repo.arn
  trust_account_id       = var.trust_account_id
  secret_ARN             = module.secret_manager.db_password_secretARN
  resource_account_id    = var.resource_account_id
  resource_region        = var.resource_region
  appConfigApplicationId = module.appconfig.appconfig_application_id
  appConfigEnvironmentId = module.appconfig.appconfig_environment_id
  appConfigProfileId     = module.appconfig.appconfig_profile_id
  github_owner           = var.github_owner
  github_repo            = var.github_repo
  github_owner_id        = var.github_owner_id
  github_repo_id         = var.github_repo_id
}

module "secret_manager" {
  source      = "../../modules/secret"
  prefix      = local.prefix
  db_password = var.db_password
}


module "github_repository" {
  source                         = "../../modules/github"
  environment                    = var.environment
  github_repo                    = var.github_repo
  github_vars                    = local.github_vars
  deploy_role_arn                = module.iam.github_deploy_role_arn
  github_reviewers_ids           = var.github_reviewers_ids
  deploy_delay                   = var.deploy_delay
  restrict_deploy_branch_pattern = var.restrict_deploy_branch_pattern
}